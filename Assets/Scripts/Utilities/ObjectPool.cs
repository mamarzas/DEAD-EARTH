using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.Utilities
{
    /// <summary>Bounded object pool with lease-safe delayed release.</summary>
    public sealed class ObjectPool : MonoBehaviour
    {
        [SerializeField] private GameObject prefab;
        [SerializeField, Min(0)] private int prewarm = 8;
        [SerializeField, Min(1)] private int maxSize = 64;

        private readonly Queue<GameObject> available = new Queue<GameObject>();
        private readonly HashSet<GameObject> owned = new HashSet<GameObject>();
        private readonly Dictionary<GameObject, uint> leaseVersions = new Dictionary<GameObject, uint>();

        private void Awake()
        {
            for (int i = 0; i < prewarm && i < maxSize; i++)
            {
                GameObject instance = Create();
                if (instance != null) available.Enqueue(instance);
            }
        }

        private GameObject Create()
        {
            if (!prefab || owned.Count >= maxSize) return null;

            GameObject instance = Instantiate(prefab, transform);
            instance.SetActive(false);
            owned.Add(instance);
            leaseVersions[instance] = 0;
            return instance;
        }

        public GameObject Get(Vector3 position, Quaternion rotation)
        {
            GameObject instance = null;
            while (available.Count > 0 && instance == null)
                instance = available.Dequeue();

            if (instance == null) instance = Create();
            if (instance == null) return null;

            AdvanceLease(instance);
            instance.transform.SetPositionAndRotation(position, rotation);
            instance.SetActive(true);
            return instance;
        }

        public void ReleaseAfter(GameObject instance, float delay)
        {
            if (!instance || !owned.Contains(instance) || !instance.activeSelf)
                return;

            uint lease = AdvanceLease(instance);
            StartCoroutine(ReleaseAfterRoutine(instance, Mathf.Max(0.01f, delay), lease));
        }

        private IEnumerator ReleaseAfterRoutine(GameObject instance, float delay, uint lease)
        {
            yield return new WaitForSeconds(delay);

            if (!instance || !owned.Contains(instance) || !instance.activeSelf)
                yield break;

            if (leaseVersions.TryGetValue(instance, out uint currentLease) && currentLease == lease)
                Release(instance);
        }

        public bool Release(GameObject instance)
        {
            if (!instance || !owned.Contains(instance) || !instance.activeSelf)
                return false;

            // Invalidate any pending timer before the object can be checked out again.
            AdvanceLease(instance);
            instance.SetActive(false);
            instance.transform.SetParent(transform, false);
            available.Enqueue(instance);
            return true;
        }

        private uint AdvanceLease(GameObject instance)
        {
            leaseVersions.TryGetValue(instance, out uint version);
            unchecked { version++; }
            leaseVersions[instance] = version;
            return version;
        }
    }
}