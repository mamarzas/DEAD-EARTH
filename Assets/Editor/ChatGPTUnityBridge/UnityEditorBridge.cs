#if UNITY_EDITOR
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Opt-in, loopback-only, read-only inspection bridge for Unity Editor.
    /// No arbitrary code execution, asset mutation, builds, or play-mode controls.
    /// </summary>
    [InitializeOnLoad]
    internal static class UnityEditorBridgeServer
    {
        internal const int Port = 43821;
        private const int MaxHeaderBytes = 8192;
        private const int MaxQueuedRequests = 64;
        private const int MaxRecentLogs = 500;
        private const int MaxLogTextLength = 3000;
        private const int MainThreadWaitMilliseconds = 5000;

        private static readonly ConcurrentQueue<PendingRequest> PendingRequests =
            new ConcurrentQueue<PendingRequest>();
        private static readonly object LogGate = new object();
        private static readonly Queue<BridgeLogEntry> RecentLogs =
            new Queue<BridgeLogEntry>();

        private static TcpListener _listener;
        private static Thread _listenerThread;
        private static volatile bool _running;
        private static string _token;
        private static int _queuedRequestCount;

        static UnityEditorBridgeServer()
        {
            AssemblyReloadEvents.beforeAssemblyReload += Stop;
            EditorApplication.quitting += Stop;
            Application.logMessageReceivedThreaded += CaptureLog;
        }

        internal static bool IsRunning
        {
            get { return _running && _listener != null; }
        }

        internal static string AccessToken
        {
            get { return _token ?? string.Empty; }
        }

        internal static string Endpoint
        {
            get { return "http://127.0.0.1:" + Port + "/v1/"; }
        }

        internal static bool Start(out string error)
        {
            error = string.Empty;
            if (IsRunning)
                return true;

            try
            {
                _token = CreateAccessToken();
                _listener = new TcpListener(IPAddress.Loopback, Port);
                _listener.Start(4);
                _running = true;
                EditorApplication.update += PumpRequests;

                _listenerThread = new Thread(ListenLoop);
                _listenerThread.IsBackground = true;
                _listenerThread.Name = "DEAD-EARTH Unity Editor Bridge";
                _listenerThread.Start();
                return true;
            }
            catch (Exception exception)
            {
                error = exception.GetType().Name + ": " + exception.Message;
                Stop();
                return false;
            }
        }

        internal static void Stop()
        {
            _running = false;
            EditorApplication.update -= PumpRequests;

            TcpListener listener = _listener;
            _listener = null;
            if (listener != null)
            {
                try { listener.Stop(); }
                catch { }
            }

            Thread thread = _listenerThread;
            _listenerThread = null;
            if (thread != null && thread.IsAlive && Thread.CurrentThread != thread)
            {
                try { thread.Join(250); }
                catch { }
            }

            _token = null;
        }

        internal static string RotateAccessToken()
        {
            if (!IsRunning)
                return string.Empty;

            _token = CreateAccessToken();
            return _token;
        }

        private static string CreateAccessToken()
        {
            byte[] bytes = new byte[32];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create())
                generator.GetBytes(bytes);

            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }

        private static void ListenLoop()
        {
            while (_running)
            {
                TcpListener listener = _listener;
                if (listener == null)
                    break;

                TcpClient client = null;
                try
                {
                    client = listener.AcceptTcpClient();
                    client.ReceiveTimeout = 1500;
                    client.SendTimeout = 2000;
                    HandleClient(client);
                }
                catch (SocketException)
                {
                    if (_running)
                        Thread.Sleep(50);
                }
                catch (ObjectDisposedException)
                {
                    break;
                }
                catch (IOException)
                {
                    // A client disconnected or sent an incomplete request.
                }
                catch
                {
                    // Keep the editor bridge alive after malformed local traffic.
                }
                finally
                {
                    if (client != null)
                        client.Close();
                }
            }
        }

        private static void HandleClient(TcpClient client)
        {
            IPEndPoint remote = client.Client.RemoteEndPoint as IPEndPoint;
            if (remote == null || !IPAddress.IsLoopback(remote.Address))
            {
                WriteResponse(client.GetStream(), 403, ErrorJson("loopback_only"));
                return;
            }

            NetworkStream stream = client.GetStream();
            string headerBlock = ReadHeaders(stream);
            if (string.IsNullOrEmpty(headerBlock))
            {
                WriteResponse(stream, 400, ErrorJson("invalid_or_oversized_headers"));
                return;
            }

            string[] lines = headerBlock.Split(new[] { "\r\n" }, StringSplitOptions.None);
            if (lines.Length == 0)
            {
                WriteResponse(stream, 400, ErrorJson("invalid_request"));
                return;
            }

            string[] requestParts = lines[0].Split(' ');
            if (requestParts.Length != 3 || !requestParts[1].StartsWith("/", StringComparison.Ordinal) ||
                requestParts[1].StartsWith("//", StringComparison.Ordinal))
            {
                WriteResponse(stream, 400, ErrorJson("invalid_request_line"));
                return;
            }

            Dictionary<string, string> headers =
                new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 1; i < lines.Length; i++)
            {
                int separator = lines[i].IndexOf(':');
                if (separator <= 0)
                    continue;

                string key = lines[i].Substring(0, separator).Trim();
                string value = lines[i].Substring(separator + 1).Trim();
                headers[key] = value;
            }

            string suppliedToken;
            if (!headers.TryGetValue("Authorization", out suppliedToken) ||
                !IsAuthorized(suppliedToken))
            {
                WriteResponse(stream, 401, ErrorJson("unauthorized"));
                return;
            }

            if (!string.Equals(requestParts[0], "GET", StringComparison.OrdinalIgnoreCase))
            {
                WriteResponse(stream, 405, ErrorJson("read_only_get_endpoints"));
                return;
            }

            string contentLength;
            if ((headers.TryGetValue("Content-Length", out contentLength) &&
                 contentLength != "0") || headers.ContainsKey("Transfer-Encoding"))
            {
                WriteResponse(stream, 400, ErrorJson("request_body_not_supported"));
                return;
            }

            Uri requestUri;
            if (!Uri.TryCreate("http://127.0.0.1" + requestParts[1], UriKind.Absolute, out requestUri))
            {
                WriteResponse(stream, 400, ErrorJson("invalid_path"));
                return;
            }

            if (Interlocked.Increment(ref _queuedRequestCount) > MaxQueuedRequests)
            {
                Interlocked.Decrement(ref _queuedRequestCount);
                WriteResponse(stream, 503, ErrorJson("editor_request_queue_full"));
                return;
            }

            PendingRequest request = new PendingRequest
            {
                Path = requestUri.AbsolutePath,
                Query = requestUri.Query
            };
            PendingRequests.Enqueue(request);

            bool completed = request.Completed.Wait(MainThreadWaitMilliseconds);
            if (completed)
                WriteResponse(stream, request.StatusCode, request.ResponseJson);
            else
                WriteResponse(stream, 503, ErrorJson("editor_busy_or_not_pumping"));

            Interlocked.Decrement(ref _queuedRequestCount);
        }

        private static string ReadHeaders(NetworkStream stream)
        {
            byte[] buffer = new byte[MaxHeaderBytes];
            int count = 0;

            while (count < buffer.Length)
            {
                int value = stream.ReadByte();
                if (value < 0)
                    return null;

                buffer[count++] = (byte)value;
                if (count >= 4 &&
                    buffer[count - 4] == 13 && buffer[count - 3] == 10 &&
                    buffer[count - 2] == 13 && buffer[count - 1] == 10)
                    return Encoding.ASCII.GetString(buffer, 0, count);
            }

            return null;
        }

        private static bool IsAuthorized(string authorizationHeader)
        {
            const string prefix = "Bearer ";
            if (string.IsNullOrEmpty(_token) ||
                !authorizationHeader.StartsWith(prefix, StringComparison.Ordinal))
                return false;

            string supplied = authorizationHeader.Substring(prefix.Length);
            if (supplied.Length != _token.Length)
                return false;

            int difference = 0;
            for (int i = 0; i < supplied.Length; i++)
                difference |= supplied[i] ^ _token[i];

            return difference == 0;
        }

        private static void WriteResponse(NetworkStream stream, int statusCode, string json)
        {
            if (stream == null || !stream.CanWrite)
                return;

            byte[] body = Encoding.UTF8.GetBytes(json ?? "{}");
            string statusText = statusCode == 200 ? "OK" :
                statusCode == 400 ? "Bad Request" :
                statusCode == 401 ? "Unauthorized" :
                statusCode == 403 ? "Forbidden" :
                statusCode == 404 ? "Not Found" :
                statusCode == 405 ? "Method Not Allowed" : "Service Unavailable";

            string header = "HTTP/1.1 " + statusCode + " " + statusText + "\r\n" +
                "Content-Type: application/json; charset=utf-8\r\n" +
                "Content-Length: " + body.Length + "\r\n" +
                "Cache-Control: no-store\r\n" +
                "X-Content-Type-Options: nosniff\r\n" +
                "Connection: close\r\n\r\n";

            byte[] headerBytes = Encoding.ASCII.GetBytes(header);
            try
            {
                stream.Write(headerBytes, 0, headerBytes.Length);
                stream.Write(body, 0, body.Length);
                stream.Flush();
            }
            catch
            {
                // Client may have disconnected.
            }
        }

        private static void PumpRequests()
        {
            int processed = 0;
            PendingRequest request;

            while (processed < 8 && PendingRequests.TryDequeue(out request))
            {
                processed++;
                try
                {
                    if (!IsKnownRoute(request.Path))
                    {
                        request.StatusCode = 404;
                        request.ResponseJson = ErrorJson("route_not_found");
                    }
                    else
                    {
                        request.StatusCode = 200;
                        request.ResponseJson = Route(request.Path, request.Query);
                    }
                }
                catch (Exception exception)
                {
                    request.StatusCode = 500;
                    request.ResponseJson = ErrorJson("editor_inspection_failed",
                        exception.GetType().Name + ": " + exception.Message);
                }
                finally
                {
                    request.Completed.Set();
                }
            }
        }

        private static bool IsKnownRoute(string path)
        {
            switch (path)
            {
                case "/v1/health":
                case "/v1/editor/state":
                case "/v1/selection":
                case "/v1/scene/hierarchy":
                case "/v1/console":
                case "/v1/scene/diagnostics":
                case "/v1/capabilities":
                    return true;
                default:
                    return false;
            }
        }

        private static string Route(string path, string query)
        {
            switch (path)
            {
                case "/v1/health":
                    return JsonUtility.ToJson(new HealthDto
                    {
                        ok = true,
                        service = "DEAD-EARTH Unity Editor Bridge",
                        editorVersion = Application.unityVersion,
                        readOnly = true
                    });

                case "/v1/editor/state":
                    return BuildEditorState();

                case "/v1/selection":
                    return BuildSelection();

                case "/v1/scene/hierarchy":
                    return BuildHierarchy(query);

                case "/v1/console":
                    return BuildConsole(query);

                case "/v1/scene/diagnostics":
                    return BuildSceneDiagnostics();

                case "/v1/capabilities":
                    return BuildCapabilities();

                default:
                    return ErrorJson("route_not_found");
            }
        }

        private static string BuildEditorState()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            return JsonUtility.ToJson(new EditorStateDto
            {
                ok = true,
                service = "DEAD-EARTH Unity Editor Bridge",
                unityVersion = Application.unityVersion,
                productName = Application.productName,
                isPlaying = EditorApplication.isPlaying,
                isPaused = EditorApplication.isPaused,
                isCompiling = EditorApplication.isCompiling,
                isUpdating = EditorApplication.isUpdating,
                isBatchMode = Application.isBatchMode,
                activeBuildTarget = EditorUserBuildSettings.activeBuildTarget.ToString(),
                activeSceneName = scene.IsValid() ? scene.name : string.Empty,
                activeScenePath = scene.IsValid() ? scene.path : string.Empty,
                activeSceneIsDirty = scene.IsValid() && scene.isDirty,
                activeSceneIsLoaded = scene.IsValid() && scene.isLoaded,
                selectedObjectCount = Selection.gameObjects.Length,
                renderPipeline = GraphicsSettings.currentRenderPipeline == null
                    ? "Built-in" : GraphicsSettings.currentRenderPipeline.GetType().FullName,
                editorTimeSinceStartup = EditorApplication.timeSinceStartup
            });
        }

        private static string BuildSelection()
        {
            GameObject[] selected = Selection.gameObjects;
            List<SelectedObjectDto> objects = new List<SelectedObjectDto>();

            for (int i = 0; i < selected.Length; i++)
            {
                GameObject gameObject = selected[i];
                if (!gameObject)
                    continue;

                Component[] components = gameObject.GetComponents<Component>();
                List<string> componentNames = new List<string>();
                for (int c = 0; c < components.Length; c++)
                {
                    if (components[c] != null)
                        componentNames.Add(components[c].GetType().FullName);
                    else
                        componentNames.Add("<Missing Script>");
                }

                objects.Add(new SelectedObjectDto
                {
                    name = gameObject.name,
                    instanceId = gameObject.GetInstanceID(),
                    hierarchyPath = GetHierarchyPath(gameObject.transform),
                    tag = gameObject.tag,
                    layer = gameObject.layer,
                    activeSelf = gameObject.activeSelf,
                    activeInHierarchy = gameObject.activeInHierarchy,
                    sceneName = gameObject.scene.IsValid() ? gameObject.scene.name : string.Empty,
                    components = componentNames.ToArray()
                });
            }

            return JsonUtility.ToJson(new SelectionDto
            {
                ok = true,
                count = objects.Count,
                objects = objects.ToArray()
            });
        }

        private static string BuildHierarchy(string query)
        {
            int maxDepth = Mathf.Clamp(GetQueryInt(query, "maxDepth", 3), 0, 6);
            int maxNodes = Mathf.Clamp(GetQueryInt(query, "maxNodes", 200), 1, 500);
            Scene scene = EditorSceneManager.GetActiveScene();

            HierarchyBuildState state = new HierarchyBuildState
            {
                maxDepth = maxDepth,
                maxNodes = maxNodes,
                nodeCount = 0,
                truncated = false
            };

            List<HierarchyNodeDto> roots = new List<HierarchyNodeDto>();
            if (scene.IsValid() && scene.isLoaded)
            {
                GameObject[] sceneRoots = scene.GetRootGameObjects();
                for (int i = 0; i < sceneRoots.Length; i++)
                {
                    if (state.nodeCount >= state.maxNodes)
                    {
                        state.truncated = true;
                        break;
                    }

                    HierarchyNodeDto node = BuildNode(sceneRoots[i], 0, state);
                    if (node != null)
                        roots.Add(node);
                }
            }

            return JsonUtility.ToJson(new HierarchyDto
            {
                ok = true,
                sceneName = scene.IsValid() ? scene.name : string.Empty,
                maxDepth = maxDepth,
                maxNodes = maxNodes,
                nodeCount = state.nodeCount,
                truncated = state.truncated,
                roots = roots.ToArray()
            });
        }

        private static HierarchyNodeDto BuildNode(
            GameObject gameObject, int depth, HierarchyBuildState state)
        {
            if (!gameObject || state.nodeCount >= state.maxNodes)
            {
                state.truncated = true;
                return null;
            }

            state.nodeCount++;
            Component[] components = gameObject.GetComponents<Component>();
            List<string> names = new List<string>();
            for (int i = 0; i < components.Length; i++)
                names.Add(components[i] == null ? "<Missing Script>" : components[i].GetType().Name);

            HierarchyNodeDto node = new HierarchyNodeDto
            {
                name = gameObject.name,
                instanceId = gameObject.GetInstanceID(),
                activeSelf = gameObject.activeSelf,
                activeInHierarchy = gameObject.activeInHierarchy,
                layer = gameObject.layer,
                componentTypes = names.ToArray(),
                children = new HierarchyNodeDto[0]
            };

            if (depth >= state.maxDepth)
            {
                if (gameObject.transform.childCount > 0)
                    state.truncated = true;
                return node;
            }

            List<HierarchyNodeDto> children = new List<HierarchyNodeDto>();
            for (int i = 0; i < gameObject.transform.childCount; i++)
            {
                if (state.nodeCount >= state.maxNodes)
                {
                    state.truncated = true;
                    break;
                }

                HierarchyNodeDto child = BuildNode(
                    gameObject.transform.GetChild(i).gameObject, depth + 1, state);
                if (child != null)
                    children.Add(child);
            }

            node.children = children.ToArray();
            return node;
        }

        private static string BuildConsole(string query)
        {
            int limit = Mathf.Clamp(GetQueryInt(query, "limit", 80), 1, 200);
            List<BridgeLogEntry> copy = new List<BridgeLogEntry>();

            lock (LogGate)
            {
                BridgeLogEntry[] snapshot = RecentLogs.ToArray();
                int start = Math.Max(0, snapshot.Length - limit);
                for (int i = start; i < snapshot.Length; i++)
                    copy.Add(snapshot[i]);
            }

            return JsonUtility.ToJson(new ConsoleDto
            {
                ok = true,
                count = copy.Count,
                entries = copy.ToArray()
            });
        }

        private static string BuildSceneDiagnostics()
        {
            Scene scene = EditorSceneManager.GetActiveScene();
            int objectCount = 0;
            int missingScriptCount = 0;

            if (scene.IsValid() && scene.isLoaded)
            {
                GameObject[] roots = scene.GetRootGameObjects();
                for (int i = 0; i < roots.Length; i++)
                    CountDiagnostics(roots[i], ref objectCount, ref missingScriptCount);
            }

            return JsonUtility.ToJson(new SceneDiagnosticsDto
            {
                ok = true,
                sceneName = scene.IsValid() ? scene.name : string.Empty,
                sceneIsDirty = scene.IsValid() && scene.isDirty,
                gameObjectCount = objectCount,
                missingScriptCount = missingScriptCount
            });
        }

        private static void CountDiagnostics(
            GameObject gameObject, ref int objectCount, ref int missingScriptCount)
        {
            if (!gameObject)
                return;

            objectCount++;
            missingScriptCount += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(gameObject);

            for (int i = 0; i < gameObject.transform.childCount; i++)
                CountDiagnostics(gameObject.transform.GetChild(i).gameObject,
                    ref objectCount, ref missingScriptCount);
        }

        private static string BuildCapabilities()
        {
            return JsonUtility.ToJson(new CapabilitiesDto
            {
                ok = true,
                transport = "HTTP over IPv4 loopback",
                endpoint = Endpoint,
                authentication = "Authorization: Bearer <session token>",
                mutatingOperations = false,
                arbitraryCodeExecution = false,
                endpoints = new[]
                {
                    "GET /v1/health",
                    "GET /v1/editor/state",
                    "GET /v1/selection",
                    "GET /v1/scene/hierarchy?maxDepth=3&maxNodes=200",
                    "GET /v1/console?limit=80",
                    "GET /v1/scene/diagnostics",
                    "GET /v1/capabilities"
                }
            });
        }

        private static void CaptureLog(string condition, string stackTrace, LogType type)
        {
            BridgeLogEntry entry = new BridgeLogEntry
            {
                timestampUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
                type = type.ToString(),
                message = Truncate(condition, MaxLogTextLength),
                stackTrace = Truncate(stackTrace, MaxLogTextLength)
            };

            lock (LogGate)
            {
                while (RecentLogs.Count >= MaxRecentLogs)
                    RecentLogs.Dequeue();
                RecentLogs.Enqueue(entry);
            }
        }

        private static int GetQueryInt(string query, string key, int fallback)
        {
            if (string.IsNullOrEmpty(query))
                return fallback;

            string trimmed = query.TrimStart('?').Split('#')[0];
            string[] pairs = trimmed.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                string[] parts = pairs[i].Split('=');
                if (parts.Length == 2 &&
                    string.Equals(Uri.UnescapeDataString(parts[0]), key, StringComparison.Ordinal))
                {
                    int parsed;
                    if (int.TryParse(Uri.UnescapeDataString(parts[1]), out parsed))
                        return parsed;
                }
            }

            return fallback;
        }

        private static string GetHierarchyPath(Transform transform)
        {
            if (!transform)
                return string.Empty;

            Stack<string> parts = new Stack<string>();
            Transform current = transform;
            while (current != null)
            {
                parts.Push(current.name);
                current = current.parent;
            }

            return string.Join("/", parts.ToArray());
        }

        private static string Truncate(string value, int maxLength)
        {
            if (string.IsNullOrEmpty(value) || value.Length <= maxLength)
                return value ?? string.Empty;
            return value.Substring(0, maxLength) + "…";
        }

        private static string ErrorJson(string code, string message = "")
        {
            return JsonUtility.ToJson(new ErrorDto
            {
                ok = false,
                error = code,
                message = message ?? string.Empty
            });
        }

        [Serializable]
        private sealed class PendingRequest
        {
            internal string Path;
            internal string Query;
            internal int StatusCode;
            internal string ResponseJson;
            internal readonly ManualResetEventSlim Completed = new ManualResetEventSlim(false);
        }

        private sealed class HierarchyBuildState
        {
            internal int maxDepth;
            internal int maxNodes;
            internal int nodeCount;
            internal bool truncated;
        }

        [Serializable] private sealed class ErrorDto
        {
            public bool ok;
            public string error;
            public string message;
        }

        [Serializable] private sealed class HealthDto
        {
            public bool ok;
            public string service;
            public string editorVersion;
            public bool readOnly;
        }

        [Serializable] private sealed class EditorStateDto
        {
            public bool ok;
            public string service;
            public string unityVersion;
            public string productName;
            public bool isPlaying;
            public bool isPaused;
            public bool isCompiling;
            public bool isUpdating;
            public bool isBatchMode;
            public string activeBuildTarget;
            public string activeSceneName;
            public string activeScenePath;
            public bool activeSceneIsDirty;
            public bool activeSceneIsLoaded;
            public int selectedObjectCount;
            public string renderPipeline;
            public double editorTimeSinceStartup;
        }

        [Serializable] private sealed class SelectionDto
        {
            public bool ok;
            public int count;
            public SelectedObjectDto[] objects;
        }

        [Serializable] private sealed class SelectedObjectDto
        {
            public string name;
            public int instanceId;
            public string hierarchyPath;
            public string tag;
            public int layer;
            public bool activeSelf;
            public bool activeInHierarchy;
            public string sceneName;
            public string[] components;
        }

        [Serializable] private sealed class HierarchyDto
        {
            public bool ok;
            public string sceneName;
            public int maxDepth;
            public int maxNodes;
            public int nodeCount;
            public bool truncated;
            public HierarchyNodeDto[] roots;
        }

        [Serializable] private sealed class HierarchyNodeDto
        {
            public string name;
            public int instanceId;
            public bool activeSelf;
            public bool activeInHierarchy;
            public int layer;
            public string[] componentTypes;
            public HierarchyNodeDto[] children;
        }

        [Serializable] private sealed class ConsoleDto
        {
            public bool ok;
            public int count;
            public BridgeLogEntry[] entries;
        }

        [Serializable] private sealed class BridgeLogEntry
        {
            public string timestampUtc;
            public string type;
            public string message;
            public string stackTrace;
        }

        [Serializable] private sealed class SceneDiagnosticsDto
        {
            public bool ok;
            public string sceneName;
            public bool sceneIsDirty;
            public int gameObjectCount;
            public int missingScriptCount;
        }

        [Serializable] private sealed class CapabilitiesDto
        {
            public bool ok;
            public string transport;
            public string endpoint;
            public string authentication;
            public bool mutatingOperations;
            public bool arbitraryCodeExecution;
            public string[] endpoints;
        }
    }

    public sealed class UnityEditorBridgeWindow : EditorWindow
    {
        private Vector2 _scroll;
        private bool _showToken = true;
        private string _lastError = string.Empty;

        [MenuItem("DEAD-EARTH/AI Bridge/Local Editor Bridge")]
        private static void Open()
        {
            GetWindow<UnityEditorBridgeWindow>("Unity AI Bridge");
        }

        private void OnEnable()
        {
            minSize = new Vector2(390f, 450f);
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);
            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("DEAD-EARTH · Unity 6 Editor Bridge", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "A local, opt-in inspection bridge for an MCP-compatible desktop client. " +
                "It does not connect this Unity Editor directly to this ChatGPT conversation.",
                MessageType.Info);

            EditorGUILayout.Space(6);
            bool running = UnityEditorBridgeServer.IsRunning;
            EditorGUILayout.LabelField("Status", running ? "RUNNING" : "STOPPED",
                running ? EditorStyles.boldLabel : EditorStyles.label);
            EditorGUILayout.LabelField("Bind address", "127.0.0.1 only");
            EditorGUILayout.LabelField("Endpoint", UnityEditorBridgeServer.Endpoint);

            if (!running)
            {
                GUI.backgroundColor = new Color(0.65f, 0.9f, 0.7f);
                if (GUILayout.Button("Start local bridge", GUILayout.Height(34)))
                {
                    if (!UnityEditorBridgeServer.Start(out _lastError))
                        Debug.LogError("[Unity AI Bridge] " + _lastError);
                    GUI.FocusControl(null);
                }
                GUI.backgroundColor = Color.white;
            }
            else
            {
                EditorGUILayout.Space(5);
                _showToken = EditorGUILayout.ToggleLeft("Show session access token", _showToken);
                string token = UnityEditorBridgeServer.AccessToken;
                using (new EditorGUILayout.HorizontalScope())
                {
                    EditorGUI.BeginDisabledGroup(true);
                    EditorGUILayout.TextField("Session token", _showToken ? token : "••••••••••••••••");
                    EditorGUI.EndDisabledGroup();

                    if (GUILayout.Button("Copy", GUILayout.Width(62)))
                        EditorGUIUtility.systemCopyBuffer = token;
                }

                EditorGUILayout.HelpBox(
                    "The token exists only in this Editor session. Copy it into your local MCP client " +
                    "environment; never commit it or share it in a repository.",
                    MessageType.Warning);

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Rotate token"))
                    {
                        UnityEditorBridgeServer.RotateAccessToken();
                        GUIUtility.ExitGUI();
                    }

                    if (GUILayout.Button("Stop bridge"))
                    {
                        UnityEditorBridgeServer.Stop();
                        GUIUtility.ExitGUI();
                    }
                }
            }

            if (!string.IsNullOrEmpty(_lastError))
                EditorGUILayout.HelpBox(_lastError, MessageType.Error);

            EditorGUILayout.Space(10);
            EditorGUILayout.LabelField("Read-only capabilities", EditorStyles.boldLabel);
            EditorGUILayout.LabelField("• Editor version, play/pause/compile state and active scene");
            EditorGUILayout.LabelField("• Active-scene hierarchy with depth and node limits");
            EditorGUILayout.LabelField("• Current selection and component type names");
            EditorGUILayout.LabelField("• Recent in-memory Console messages (last 500)");
            EditorGUILayout.LabelField("• Active-scene GameObject and missing-script counts");

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Security boundaries", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Loopback-only TCP listener · random per-session bearer token · GET-only API · " +
                "no CORS · bounded request queue · no arbitrary code execution · no scene or asset writes.",
                MessageType.None);

            EditorGUILayout.Space(8);
            EditorGUILayout.LabelField("Setup guide", EditorStyles.boldLabel);
            EditorGUILayout.SelectableLabel(
                "Documentation/UNITY_EDITOR_AI_BRIDGE.md", EditorStyles.textField,
                GUILayout.Height(20));

            EditorGUILayout.EndScrollView();
        }

        private void OnDestroy()
        {
            // Closing the window does not stop a bridge the user deliberately started.
            // Use the Stop button to revoke the session token and close the listener.
        }
    }
}
#endif
