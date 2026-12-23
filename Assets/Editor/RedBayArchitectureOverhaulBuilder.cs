#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace DeadEarth.EditorTools
{
    /// <summary>
    /// Deterministic, editor-time architectural rebuild for Red Bay.
    /// Replaces the old primitive blockout structures with authored modular shells,
    /// corrugated roof meshes, façade breakup, weathered PBR materials and grounded props.
    /// Decorative geometry is deliberately collider-free; gameplay/navmesh ownership stays elsewhere.
    /// </summary>
    public static class RedBayArchitectureOverhaulBuilder
    {
        const string RootName = "RED BAY | Architectural Realism Pass";
        const string AssetRoot = "Assets/Resources/World/RedBay/Architecture";
        const string MaterialRoot = AssetRoot + "/Materials";
        const string TextureRoot = AssetRoot + "/Textures";
        const string MeshRoot = AssetRoot + "/Meshes";
        const string PrefabRoot = AssetRoot + "/Prefabs";
        const int Seed = 23122026;
        const int TextureSize = 512;

        sealed class Palette
        {
            public Material Concrete, Plaster, Timber, Steel, Rust, Glass, Canvas, Olive, Signal, Rubber, Dark;
        }

        [MenuItem("DEAD-EARTH/World/Build Red Bay Architectural Realism Pass")]
        public static void BuildIntoChapter01()
        {
            const string scenePath = "Assets/Scenes/Chapter01.unity";
            if (!File.Exists(scenePath))
                throw new FileNotFoundException("Chapter 01 scene is missing.", scenePath);
            var scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new InvalidOperationException("Unity could not open Chapter 01.");
            var world = GameObject.Find("RED BAY | 1 km Open World");
            if (!world) throw new InvalidOperationException("Build the Red Bay open world before the architecture pass.");
            Terrain terrain = world.GetComponentInChildren<Terrain>();
            Build(world.transform, terrain);
            const string worldPrefabPath = "Assets/Resources/World/RedBay/RedBay_OpenWorld.prefab";
            PrefabUtility.SaveAsPrefabAsset(world, worldPrefabPath);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("Red Bay architecture rebuilt: fishing settlement, quarantine checkpoint, generator compound, relay cabin, radar station, watchtower, bridge and wreck. Verify lighting, terrain contact and Android frame time.");
        }

        public static void Build(Transform worldRoot, Terrain terrain, bool buildChapterCorridor = true)
        {
            if (!worldRoot) throw new ArgumentNullException(nameof(worldRoot));
            EnsureFolders();
            var old = worldRoot.Find(RootName);
            if (old) UnityEngine.Object.DestroyImmediate(old.gameObject);
            Palette p = BuildPalette();

            // Upgrade the five distant district landmarks without changing their world anchors.
            UpgradeCove(worldRoot, p);
            UpgradeRadar(worldRoot, p);
            UpgradeBridge(worldRoot, p);
            UpgradeWatchtower(worldRoot, p);
            UpgradeWreck(worldRoot, p);

            var root = new GameObject(RootName);
            root.transform.SetParent(worldRoot, false);
            root.transform.localPosition = Vector3.zero;
            if (buildChapterCorridor)
                BuildChapterCorridor(root.transform, worldRoot, terrain, p);
            else
                Debug.Log("Red Bay GLB source detected; skipping duplicate Chapter 01 corridor buildings while still upgrading distant POIs.");
            MarkStatic(root.transform);
            EditorUtility.SetDirty(root);
        }

        static void UpgradeCove(Transform world, Palette p)
        {
            Transform poi = world.Find("POI 01 | Fisherman's Cove");
            if (!poi) return;
            DestroyChildrenNamed(poi, "Stilt fishing hut");
            PlacePrefab(poi, "SM_RedBay_StiltFisherHouse", Vector3.zero, p, BuildFisherHouse);
            PlacePrefab(poi, "SM_RedBay_NetDryingShed", new Vector3(16, 0, 12), p, BuildFishShed);
            PlacePrefab(poi, "SM_RedBay_FishStore", new Vector3(-19, 0, 18), p, BuildFishStore);
        }

        static void UpgradeRadar(Transform world, Palette p)
        {
            Transform poi = world.Find("POI 02 | Black Pine Radar Station");
            if (!poi) return;
            DestroyChildrenNamed(poi, "Concrete bunker", "Roof slab", "Radar mast", "Dish", "Generator shed", "Collapsed wall");
            PlacePrefab(poi, "SM_RedBay_RadarStation", Vector3.zero, p, BuildRadarStation);
            PlacePrefab(poi, "SM_RedBay_GeneratorShed", new Vector3(-14, 0, 8), p, BuildGeneratorShed);
        }

        static void UpgradeBridge(Transform world, Palette p)
        {
            Transform poi = world.Find("POI 03 | Flooded River Crossing");
            if (!poi) return;
            DestroyChildrenNamed(poi, "Bridge deck", "Broken span", "Guard rail A", "Guard rail B", "Culvert pipe");
            PlacePrefab(poi, "SM_RedBay_BrokenBridge", Vector3.zero, p, BuildBrokenBridge);
        }

        static void UpgradeWatchtower(Transform world, Palette p)
        {
            Transform poi = world.Find("POI 04 | Ridge Watchtower");
            if (!poi) return;
            DestroyChildrenNamed(poi, "Tower legs", "Observation platform", "Cabin", "Roof", "Signal pole");
            PlacePrefab(poi, "SM_RedBay_RidgeWatchtower", Vector3.zero, p, BuildWatchtower);
        }

        static void UpgradeWreck(Transform world, Palette p)
        {
            Transform poi = world.Find("POI 05 | The Salt Wreck");
            if (!poi) return;
            DestroyChildrenNamed(poi, "Broken hull", "Raised bow", "Cargo container", "Mast");
            PlacePrefab(poi, "SM_RedBay_SaltWreck", Vector3.zero, p, BuildSaltWreck);
        }

        static void BuildChapterCorridor(Transform root, Transform world, Terrain terrain, Palette p)
        {
            // Structures sit outside the preserved 37 m objective corridor. No objective,
            // patrol, floor, trigger or mission coordinate is moved by this pass.
            PlaceOnTerrain(root, world, terrain, "SM_RedBay_StiltFisherHouse", -29f, 47f, 180f, p, BuildFisherHouse);
            PlaceOnTerrain(root, world, terrain, "SM_RedBay_QuarantineCheckpoint", 29f, 108f, 270f, p, BuildCheckpoint);
            PlaceOnTerrain(root, world, terrain, "SM_RedBay_GeneratorShed", -29f, 164f, 90f, p, BuildGeneratorShed);
            PlaceOnTerrain(root, world, terrain, "SM_RedBay_FishProcessingShed", 29f, 215f, 180f, p, BuildFishShed);
            PlaceOnTerrain(root, world, terrain, "SM_RedBay_RelayCabin", -29f, 258f, 0f, p, BuildRelayCabin);
        }

        static void PlaceOnTerrain(Transform parent, Transform world, Terrain terrain, string prefabName,
            float x, float z, float yaw, Palette p, Action<Transform, Palette> builder)
        {
            float y = 0f;
            if (terrain)
            {
                Vector3 sample = new Vector3(x, terrain.transform.position.y, z);
                y = terrain.SampleHeight(sample) + terrain.transform.position.y - world.position.y;
            }
            PlacePrefab(parent, prefabName, new Vector3(x, y, z), p, builder, yaw);
        }

        static void PlacePrefab(Transform parent, string prefabName, Vector3 localPosition,
            Palette p, Action<Transform, Palette> builder, float yaw = 0f)
        {
            string path = PrefabRoot + "/" + prefabName + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!prefab)
            {
                var temporary = new GameObject(prefabName);
                builder(temporary.transform, p);
                prefab = PrefabUtility.SaveAsPrefabAsset(temporary, path);
                UnityEngine.Object.DestroyImmediate(temporary);
            }
            var instance = PrefabUtility.InstantiatePrefab(prefab, parent.gameObject.scene) as GameObject;
            if (!instance) throw new InvalidOperationException("Could not instantiate architecture prefab: " + prefabName);
            instance.name = prefabName;
            instance.transform.SetParent(parent, false);
            instance.transform.localPosition = localPosition;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale = Vector3.one;
            MarkStatic(instance.transform);
        }

        static void BuildFisherHouse(Transform root, Palette p)
        {
            const float floor = 2.05f;
            AddBox(root, "House | raised timber floor", new Vector3(0, floor, 0), new Vector3(8.8f, .42f, 6.8f), p.Timber);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                AddBox(root, "House | salt-worn stilt", new Vector3(x * 3.25f, 1.0f, z * 2.35f), new Vector3(.28f, 2.0f, .28f), p.Timber);
            AddBox(root, "House | rear wall", new Vector3(0, 4.0f, 3.12f), new Vector3(8.2f, 3.55f, .22f), p.Plaster);
            AddBox(root, "House | left wall", new Vector3(-4.05f, 4.0f, 0), new Vector3(.22f, 3.55f, 6.2f), p.Plaster);
            AddBox(root, "House | right wall", new Vector3(4.05f, 4.0f, 0), new Vector3(.22f, 3.55f, 6.2f), p.Plaster);
            AddBox(root, "House | front wall left", new Vector3(-2.45f, 4.0f, -3.12f), new Vector3(3.0f, 3.55f, .22f), p.Timber);
            AddBox(root, "House | front wall right", new Vector3(2.45f, 4.0f, -3.12f), new Vector3(3.0f, 3.55f, .22f), p.Timber);
            AddPlankCladding(root, p, -3.8f, -3.0f, 3.0f, 3.25f, 14);
            AddDoor(root, p, new Vector3(0, 3.65f, -3.28f), 1.25f, 2.65f);
            AddWindow(root, p, new Vector3(-2.45f, 4.1f, -3.29f), 1.1f, 1.15f);
            AddWindow(root, p, new Vector3(2.45f, 4.1f, -3.29f), 1.1f, 1.15f);
            AddGableRoof(root, p, 9.5f, 7.5f, 5.85f, 7.45f);
            AddBeam(root, "House | ridge cap", new Vector3(0, 7.55f, -3.9f), new Vector3(0, 7.55f, 3.9f), .12f, p.Rust);
            AddGutter(root, p, 9.0f, -3.8f, 5.65f);
            AddGutter(root, p, 9.0f, 3.8f, 5.65f);
            AddBox(root, "House | porch deck", new Vector3(0, 2.0f, -4.25f), new Vector3(4.8f, .22f, 2.0f), p.Timber);
            AddSteps(root, p, new Vector3(0, .85f, -5.15f), 4, .42f, .28f);
            AddBeam(root, "House | porch rail left", new Vector3(-2.2f, 2.8f, -4.9f), new Vector3(-2.2f, 2.8f, -3.6f), .055f, p.Timber);
            AddBeam(root, "House | porch rail right", new Vector3(2.2f, 2.8f, -4.9f), new Vector3(2.2f, 2.8f, -3.6f), .055f, p.Timber);
            AddPipe(root, p, new Vector3(4.2f, 4.8f, 2.7f), new Vector3(4.2f, .25f, 2.7f), .07f);
            AddBox(root, "House | electrical meter", new Vector3(4.2f, 3.4f, 1.7f), new Vector3(.34f, .5f, .18f), p.Olive);
            AddCrate(root, p, new Vector3(-2.9f, 2.42f, -4.2f), .65f);
            AddCrate(root, p, new Vector3(-2.25f, 2.42f, -4.1f), .52f);
            AddNetRack(root, p, new Vector3(-5.4f, 1.0f, 0f));
            AddVent(root, p, new Vector3(3.4f, 4.65f, 3.25f), .8f, .55f);
        }

        static void BuildFishShed(Transform root, Palette p)
        {
            AddBox(root, "Fish shed | stained concrete slab", new Vector3(0, .18f, 0), new Vector3(10, .36f, 8), p.Concrete);
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                AddBox(root, "Fish shed | timber post", new Vector3(x * 4.45f, 2.35f, z * 3.45f), new Vector3(.22f, 4.7f, .22f), p.Timber);
            AddBox(root, "Fish shed | rear half wall", new Vector3(0, 1.15f, 3.85f), new Vector3(9.4f, 2.0f, .2f), p.Plaster);
            AddBox(root, "Fish shed | side half wall A", new Vector3(-4.85f, 1.15f, 0), new Vector3(.2f, 2.0f, 7.6f), p.Plaster);
            AddBox(root, "Fish shed | side half wall B", new Vector3(4.85f, 1.15f, 0), new Vector3(.2f, 2.0f, 7.6f), p.Plaster);
            AddGableRoof(root, p, 11f, 8.8f, 4.4f, 6.25f);
            AddBeam(root, "Fish shed | ridge", new Vector3(0, 6.35f, -4.5f), new Vector3(0, 6.35f, 4.5f), .11f, p.Rust);
            for (int i = 0; i < 5; i++)
            {
                float x = -3.8f + i * 1.9f;
                AddBeam(root, "Fish shed | hanging rail " + i, new Vector3(x, 3.3f, -2.7f), new Vector3(x, 3.3f, 2.7f), .045f, p.Rust);
            }
            AddNetRack(root, p, new Vector3(-3.2f, .45f, 0));
            AddCrate(root, p, new Vector3(2.2f, .48f, -2.0f), .8f);
            AddCrate(root, p, new Vector3(3.1f, .48f, -2.0f), .7f);
            AddPipe(root, p, new Vector3(4.5f, 2.0f, 3.9f), new Vector3(4.5f, .3f, 3.9f), .06f);
            AddBox(root, "Fish shed | drain channel", new Vector3(0, .38f, 3.2f), new Vector3(6.8f, .035f, .12f), p.Dark);
            AddVent(root, p, new Vector3(0, 4.25f, 4.0f), 1.5f, .7f);
        }

        static void BuildFishStore(Transform root, Palette p)
        {
            BuildFisherHouse(root, p);
            AddBox(root, "Fish store | faded service awning", new Vector3(0, 5.15f, -4.4f), new Vector3(5.2f, .12f, 2.0f), p.Signal);
            AddBeam(root, "Fish store | awning support A", new Vector3(-2.3f, 5.0f, -5.2f), new Vector3(-2.3f, 3.0f, -5.2f), .045f, p.Rust);
            AddBeam(root, "Fish store | awning support B", new Vector3(2.3f, 5.0f, -5.2f), new Vector3(2.3f, 3.0f, -5.2f), .045f, p.Rust);
            AddBox(root, "Fish store | closed service hatch", new Vector3(0, 3.8f, -3.42f), new Vector3(1.7f, 1.2f, .08f), p.Steel);
        }

        static void BuildCheckpoint(Transform root, Palette p)
        {
            AddBox(root, "Checkpoint | concrete foundation", new Vector3(0, .2f, 0), new Vector3(9.5f, .4f, 7), p.Concrete);
            AddBox(root, "Checkpoint | guard booth body", new Vector3(-1.6f, 1.9f, 0), new Vector3(4.8f, 3.4f, 4.6f), p.Plaster);
            AddBox(root, "Checkpoint | reinforced roof", new Vector3(-1.6f, 3.75f, 0), new Vector3(5.2f, .3f, 5), p.Steel);
            AddWindow(root, p, new Vector3(-1.6f, 2.15f, -2.36f), 2.5f, 1.0f);
            AddDoor(root, p, new Vector3(-1.6f, 1.7f, 2.36f), 1.0f, 2.6f);
            AddBox(root, "Checkpoint | inspection counter", new Vector3(1.0f, 1.0f, -2.0f), new Vector3(1.5f, .15f, .5f), p.Timber);
            AddBeam(root, "Checkpoint | gate post A", new Vector3(3.2f, .2f, -3.0f), new Vector3(3.2f, 3.4f, -3.0f), .14f, p.Rust);
            AddBeam(root, "Checkpoint | gate post B", new Vector3(3.2f, .2f, 3.0f), new Vector3(3.2f, 3.4f, 3.0f), .14f, p.Rust);
            AddBeam(root, "Checkpoint | barrier arm", new Vector3(3.2f, 2.1f, -3.0f), new Vector3(3.2f, 2.1f, 3.0f), .075f, p.Signal);
            AddChainLink(root, p, new Vector3(-5.5f, 1.35f, 0), 2.4f, 2.7f);
            AddChainLink(root, p, new Vector3(5.3f, 1.35f, 0), 2.4f, 2.7f);
            AddSandbag(root, p, new Vector3(1.4f, .55f, 3.2f));
            AddSandbag(root, p, new Vector3(2.3f, .55f, 3.2f));
            AddFloodlight(root, p, new Vector3(-4.3f, 4.2f, -2.5f));
            AddFloodlight(root, p, new Vector3(4.2f, 4.2f, 2.5f));
            AddBox(root, "Checkpoint | warning panel", new Vector3(0, 2.9f, -2.43f), new Vector3(1.5f, .48f, .08f), p.Signal);
        }

        static void BuildGeneratorShed(Transform root, Palette p)
        {
            AddBox(root, "Generator shed | concrete plinth", new Vector3(0, .22f, 0), new Vector3(7.8f, .44f, 6.8f), p.Concrete);
            AddBox(root, "Generator shed | rear wall", new Vector3(0, 2.0f, 3.25f), new Vector3(7.2f, 3.2f, .2f), p.Steel);
            AddBox(root, "Generator shed | side wall A", new Vector3(-3.55f, 2.0f, 0), new Vector3(.2f, 3.2f, 6.3f), p.Steel);
            AddBox(root, "Generator shed | side wall B", new Vector3(3.55f, 2.0f, 0), new Vector3(.2f, 3.2f, 6.3f), p.Steel);
            AddGableRoof(root, p, 8.0f, 7.0f, 3.6f, 4.75f);
            AddDoor(root, p, new Vector3(0, 1.85f, -3.35f), 1.7f, 2.8f);
            AddVent(root, p, new Vector3(-3.68f, 2.1f, 0), 1.8f, 1.0f);
            AddBox(root, "Generator | acoustic enclosure", new Vector3(0, 1.15f, .3f), new Vector3(2.6f, 1.6f, 1.3f), p.Olive);
            for (int i = 0; i < 9; i++)
                AddBox(root, "Generator | cooling grille " + i, new Vector3(-1.05f + i * .26f, 1.2f, -.38f), new Vector3(.035f, .95f, .04f), p.Dark);
            AddPipe(root, p, new Vector3(1.3f, 2.2f, 1.0f), new Vector3(1.3f, 5.1f, 1.0f), .11f);
            AddBox(root, "Generator | exhaust cap", new Vector3(1.3f, 5.1f, 1.0f), new Vector3(.48f, .08f, .48f), p.Rust);
            AddCylinder(root, "Generator | fuel tank", new Vector3(-2.1f, .95f, 2.0f), new Vector3(.72f, .85f, .72f), p.Rust);
            AddPipe(root, p, new Vector3(-2.1f, 1.8f, 2.0f), new Vector3(-1.0f, 2.0f, 2.0f), .045f);
            AddCable(root, p, new Vector3(-3.4f, 2.9f, -2.8f), new Vector3(3.4f, 2.9f, -2.8f));
            AddBox(root, "Generator | junction box", new Vector3(3.7f, 2.1f, -1.6f), new Vector3(.45f, .65f, .3f), p.Olive);
        }

        static void BuildRelayCabin(Transform root, Palette p)
        {
            AddBox(root, "Relay cabin | raised concrete plinth", new Vector3(0, .25f, 0), new Vector3(7.5f, .5f, 6.5f), p.Concrete);
            AddBox(root, "Relay cabin | rear shell", new Vector3(0, 2.0f, 3.05f), new Vector3(7.0f, 3.1f, .2f), p.Plaster);
            AddBox(root, "Relay cabin | side shell A", new Vector3(-3.4f, 2.0f, 0), new Vector3(.2f, 3.1f, 6.0f), p.Plaster);
            AddBox(root, "Relay cabin | side shell B", new Vector3(3.4f, 2.0f, 0), new Vector3(.2f, 3.1f, 6.0f), p.Plaster);
            AddBox(root, "Relay cabin | front shell", new Vector3(0, 2.0f, -3.05f), new Vector3(7.0f, 3.1f, .2f), p.Plaster);
            AddDoor(root, p, new Vector3(0, 1.75f, -3.18f), 1.2f, 2.5f);
            AddWindow(root, p, new Vector3(-2.2f, 2.15f, -3.2f), .9f, .9f);
            AddWindow(root, p, new Vector3(2.2f, 2.15f, -3.2f), .9f, .9f);
            AddGableRoof(root, p, 8.0f, 7.0f, 3.65f, 4.75f);
            AddAntenna(root, p, new Vector3(2.6f, 4.8f, 2.3f), 7.5f);
            AddSolarPanel(root, p, new Vector3(-1.8f, 4.95f, .4f));
            AddCable(root, p, new Vector3(2.6f, 3.6f, 2.3f), new Vector3(2.6f, .5f, 2.3f));
            AddBox(root, "Relay cabin | battery cabinet", new Vector3(-4.1f, .8f, 1.2f), new Vector3(.8f, 1.4f, 1.0f), p.Olive);
            AddBox(root, "Relay cabin | weather hood", new Vector3(0, 3.8f, 3.25f), new Vector3(2.0f, .45f, .3f), p.Steel);
        }

        static void BuildRadarStation(Transform root, Palette p)
        {
            AddBox(root, "Radar | reinforced slab", new Vector3(0, .25f, 0), new Vector3(20, .5f, 16), p.Concrete);
            AddBox(root, "Radar | rear wall", new Vector3(0, 2.5f, 7.55f), new Vector3(18, 4.5f, .35f), p.Concrete);
            AddBox(root, "Radar | west wall", new Vector3(-8.8f, 2.5f, 0), new Vector3(.35f, 4.5f, 15), p.Concrete);
            AddBox(root, "Radar | east wall", new Vector3(8.8f, 2.5f, 0), new Vector3(.35f, 4.5f, 15), p.Concrete);
            AddBox(root, "Radar | front wall", new Vector3(0, 2.5f, -7.55f), new Vector3(18, 4.5f, .35f), p.Concrete);
            AddBox(root, "Radar | roof slab", new Vector3(0, 4.9f, 0), new Vector3(19, .45f, 16), p.Steel);
            AddDoor(root, p, new Vector3(0, 2.0f, -7.8f), 1.5f, 3.2f);
            AddWindow(root, p, new Vector3(-5.6f, 2.8f, -7.8f), 2.2f, 1.0f);
            AddWindow(root, p, new Vector3(5.6f, 2.8f, -7.8f), 2.2f, 1.0f);
            AddVent(root, p, new Vector3(9.0f, 3.0f, 2.0f), 2.0f, 1.5f);
            AddAntenna(root, p, new Vector3(6.8f, 5.2f, 4.8f), 10f);
            AddSolarPanel(root, p, new Vector3(-4.5f, 5.3f, 1.0f));
            AddPipe(root, p, new Vector3(-9.0f, 3.2f, 5.5f), new Vector3(-9.0f, .35f, 5.5f), .12f);
            AddFloodlight(root, p, new Vector3(-8.0f, 7.0f, -6.0f));
            AddFloodlight(root, p, new Vector3(8.0f, 7.0f, -6.0f));
            AddBox(root, "Radar | equipment cabinet", new Vector3(-6.0f, 1.2f, 4.0f), new Vector3(1.2f, 2.0f, 1.0f), p.Olive);
            AddCable(root, p, new Vector3(6.8f, 5.2f, 4.8f), new Vector3(2.0f, 3.0f, 7.4f));
        }

        static void BuildWatchtower(Transform root, Palette p)
        {
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 foot = new Vector3(x * 3.0f, .2f, z * 2.7f);
                Vector3 head = new Vector3(x * 2.2f, 12.5f, z * 2.0f);
                AddBeam(root, "Watchtower | tapered steel leg", foot, head, .18f, p.Rust);
                AddBeam(root, "Watchtower | diagonal brace", new Vector3(x * 3.0f, 3.0f, z * 2.7f),
                    new Vector3(-x * 3.0f, 8.8f, z * 2.7f), .075f, p.Steel);
            }
            AddBox(root, "Watchtower | observation deck", new Vector3(0, 12.5f, 0), new Vector3(10, .7f, 8), p.Timber);
            AddBox(root, "Watchtower | cabin rear", new Vector3(0, 15.0f, 2.7f), new Vector3(7, 4.4f, .2f), p.Steel);
            AddBox(root, "Watchtower | cabin sides", new Vector3(-3.4f, 15.0f, 0), new Vector3(.2f, 4.4f, 5.5f), p.Steel);
            AddBox(root, "Watchtower | cabin front", new Vector3(0, 15.0f, -2.7f), new Vector3(7, 4.4f, .2f), p.Steel);
            AddWindow(root, p, new Vector3(-1.9f, 15.2f, -2.85f), 1.5f, 1.6f);
            AddWindow(root, p, new Vector3(1.9f, 15.2f, -2.85f), 1.5f, 1.6f);
            AddGableRoof(root, p, 8.2f, 6.8f, 17.25f, 19.0f);
            AddLadder(root, p, new Vector3(-4.0f, .3f, 3.0f), 12f);
            AddAntenna(root, p, new Vector3(3.4f, 18.8f, 2.5f), 5.0f);
            AddFloodlight(root, p, new Vector3(-3.8f, 18.2f, -2.3f));
            AddBox(root, "Watchtower | signal cabinet", new Vector3(4.1f, 13.2f, 2.7f), new Vector3(.6f, 1.2f, .6f), p.Olive);
        }

        static void BuildBrokenBridge(Transform root, Palette p)
        {
            AddBox(root, "Bridge | poured concrete deck", Vector3.up * 2.1f, new Vector3(24, 1.1f, 8), p.Concrete);
            for (int i = 0; i < 8; i++)
            {
                float x = -10.5f + i * 3.0f;
                AddBox(root, "Bridge | expansion joint " + i, new Vector3(x, 2.68f, 0), new Vector3(.07f, .025f, 7.7f), p.Dark);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                for (int i = 0; i < 9; i++)
                {
                    float x = -11f + i * 2.75f;
                    AddBeam(root, "Bridge | guard post", new Vector3(x, 2.7f, side * 3.8f),
                        new Vector3(x, 4.0f, side * 3.8f), .085f, p.Rust);
                }
                AddBeam(root, "Bridge | galvanized guard rail", new Vector3(-12f, 3.9f, side * 3.8f),
                    new Vector3(12f, 3.9f, side * 3.8f), .11f, p.Steel);
                AddBeam(root, "Bridge | lower guard rail", new Vector3(-12f, 3.15f, side * 3.8f),
                    new Vector3(12f, 3.15f, side * 3.8f), .055f, p.Steel);
            }
            AddBox(root, "Bridge | fractured span", new Vector3(17, 1.45f, 2.8f), new Vector3(8, .7f, 6.2f), p.Rust, new Vector3(0, 0, 9));
            AddCylinder(root, "Bridge | culvert pipe", new Vector3(-10, .25f, 0), new Vector3(2.2f, 4f, 2.2f), p.Rust);
            AddFloodlight(root, p, new Vector3(-10, 5.1f, -4.2f));
            AddFloodlight(root, p, new Vector3(10, 5.1f, 4.2f));
            for (int i = 0; i < 6; i++)
                AddSandbag(root, p, new Vector3(-7f + i * 1.0f, 2.9f, -2.4f));
        }

        static void BuildSaltWreck(Transform root, Palette p)
        {
            AddBox(root, "Wreck | lower corroded hull", new Vector3(0, 1.2f, 0), new Vector3(30, 2.4f, 8), p.Rust);
            AddBox(root, "Wreck | raised bow", new Vector3(-12, 3.0f, 0), new Vector3(7, 3.6f, 7.6f), p.Concrete, new Vector3(0, 0, -8));
            for (int i = 0; i < 12; i++)
            {
                float x = -13f + i * 2.35f;
                AddBeam(root, "Wreck | exposed rib " + i, new Vector3(x, .4f, -4.0f), new Vector3(x, 2.5f, -3.1f), .12f, p.Steel);
                AddBeam(root, "Wreck | exposed rib " + i, new Vector3(x, .4f, 4.0f), new Vector3(x, 2.5f, 3.1f), .12f, p.Steel);
            }
            AddBox(root, "Wreck | damaged cargo container", new Vector3(7, 2.4f, 1.8f), new Vector3(8, 4.8f, 5.2f), p.Steel);
            for (int i = 0; i < 14; i++)
                AddBeam(root, "Wreck | container corrugation " + i,
                    new Vector3(3.1f + i * .58f, .6f, -0.85f), new Vector3(3.1f + i * .58f, 4.2f, -0.85f), .035f, p.Rust);
            AddAntenna(root, p, new Vector3(0, 3.2f, -1.2f), 5.5f);
            AddCable(root, p, new Vector3(0, 3.2f, -1.2f), new Vector3(-8, .4f, -3.8f));
            AddCrate(root, p, new Vector3(11, .45f, -5.2f), .85f);
            AddCrate(root, p, new Vector3(13, .45f, -5.0f), .7f);
        }

        static void AddPlankCladding(Transform root, Palette p, float x, float z, float y, float height, int count)
        {
            for (int i = 0; i < count; i++)
            {
                float px = x + (i + .5f) * (Mathf.Abs(x) * 2f / count);
                AddBox(root, "Cladding | individual weathered board " + i,
                    new Vector3(px, y, z), new Vector3(.075f, height, .055f), i % 4 == 0 ? p.Timber : p.Plaster);
            }
        }

        static void AddGableRoof(Transform root, Palette p, float width, float depth, float eaveY, float ridgeY)
        {
            Mesh mesh = CreateCorrugatedRoofMesh("SM_RedBay_CorrugatedGable_" + Mathf.RoundToInt(width * 10) + "_" + Mathf.RoundToInt(depth * 10),
                width, depth, eaveY, ridgeY);
            var go = new GameObject("Roof | individually corrugated standing seam sheets");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = p.Steel;
            renderer.shadowCastingMode = ShadowCastingMode.On;
            renderer.receiveShadows = true;
            AddBeam(root, "Roof | left fascia", new Vector3(-width * .5f, eaveY, -depth * .5f), new Vector3(-width * .5f, eaveY, depth * .5f), .10f, p.Rust);
            AddBeam(root, "Roof | right fascia", new Vector3(width * .5f, eaveY, -depth * .5f), new Vector3(width * .5f, eaveY, depth * .5f), .10f, p.Rust);
        }

        static Mesh CreateCorrugatedRoofMesh(string name, float width, float depth, float eaveY, float ridgeY)
        {
            string path = MeshRoot + "/" + name + ".asset";
            Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing) return existing;
            const int columns = 97, rows = 17;
            var vertices = new Vector3[columns * rows];
            var uv = new Vector2[vertices.Length];
            var triangles = new int[(columns - 1) * (rows - 1) * 6];
            for (int z = 0; z < rows; z++)
            for (int x = 0; x < columns; x++)
            {
                float u = x / (float)(columns - 1);
                float v = z / (float)(rows - 1);
                float px = Mathf.Lerp(-width * .5f, width * .5f, u);
                float py = Mathf.Lerp(eaveY, ridgeY, 1f - Mathf.Abs(px) / (width * .5f));
                py += Mathf.Sin(u * Mathf.PI * 32f) * .035f;
                int index = z * columns + x;
                vertices[index] = new Vector3(px, py, Mathf.Lerp(-depth * .5f, depth * .5f, v));
                uv[index] = new Vector2(u * 3f, v * 2f);
                if (x == 0 || z == 0) continue;
                int a = index - columns - 1, b = index - 1, c = index, d = index - columns;
                int t = ((z - 1) * (columns - 1) + (x - 1)) * 6;
                triangles[t] = a; triangles[t + 1] = c; triangles[t + 2] = b;
                triangles[t + 3] = a; triangles[t + 4] = d; triangles[t + 5] = c;
            }
            var mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.vertices = vertices; mesh.uv = uv; mesh.triangles = triangles;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        static void AddWindow(Transform root, Palette p, Vector3 center, float width, float height)
        {
            AddBox(root, "Window | recessed dark glass", center, new Vector3(width, height, .06f), p.Glass);
            float z = center.z - .055f;
            AddBox(root, "Window | upper timber frame", new Vector3(center.x, center.y + height * .5f, z), new Vector3(width + .18f, .12f, .16f), p.Timber);
            AddBox(root, "Window | lower timber frame", new Vector3(center.x, center.y - height * .5f, z), new Vector3(width + .18f, .12f, .16f), p.Timber);
            AddBox(root, "Window | left jamb", new Vector3(center.x - width * .5f, center.y, z), new Vector3(.12f, height, .16f), p.Timber);
            AddBox(root, "Window | right jamb", new Vector3(center.x + width * .5f, center.y, z), new Vector3(.12f, height, .16f), p.Timber);
            AddBox(root, "Window | central mullion", new Vector3(center.x, center.y, z - .02f), new Vector3(.045f, height, .07f), p.Rust);
        }

        static void AddDoor(Transform root, Palette p, Vector3 center, float width, float height)
        {
            AddBox(root, "Door | dark recessed leaf", center, new Vector3(width, height, .11f), p.Timber);
            for (int i = 0; i < 6; i++)
                AddBox(root, "Door | vertical plank " + i,
                    new Vector3(center.x - width * .42f + i * width * .168f, center.y, center.z - .065f),
                    new Vector3(.035f, height * .92f, .025f), p.Plaster);
            AddBox(root, "Door | steel latch", new Vector3(center.x + width * .34f, center.y, center.z - .12f), new Vector3(.09f, .22f, .06f), p.Rust);
            AddBox(root, "Door | lintel", new Vector3(center.x, center.y + height * .5f, center.z), new Vector3(width + .22f, .14f, .22f), p.Rust);
        }

        static void AddVent(Transform root, Palette p, Vector3 center, float width, float height)
        {
            AddBox(root, "Vent | dark recessed opening", center, new Vector3(width, height, .08f), p.Dark);
            for (int i = 0; i < 7; i++)
                AddBox(root, "Vent | louver blade " + i, new Vector3(center.x, center.y - height * .42f + i * height * .14f, center.z - .06f),
                    new Vector3(width * .9f, .045f, .06f), p.Steel);
            AddBox(root, "Vent | top hood", new Vector3(center.x, center.y + height * .52f, center.z), new Vector3(width + .2f, .1f, .2f), p.Rust);
        }

        static void AddGutter(Transform root, Palette p, float width, float z, float y)
        {
            AddBeam(root, "Gutter | corroded channel", new Vector3(-width * .5f, y, z), new Vector3(width * .5f, y, z), .055f, p.Rust);
            AddPipe(root, p, new Vector3(width * .48f, y, z), new Vector3(width * .48f, .25f, z), .045f);
        }

        static void AddSteps(Transform root, Palette p, Vector3 basePosition, int count, float rise, float run)
        {
            for (int i = 0; i < count; i++)
                AddBox(root, "Porch | worn stair tread " + i,
                    basePosition + new Vector3(0, i * rise, i * run), new Vector3(2.0f, .13f, .42f), p.Timber);
        }

        static void AddNetRack(Transform root, Palette p, Vector3 center)
        {
            AddBeam(root, "Fishing rack | top rail", center + new Vector3(-1.1f, 2.1f, 0), center + new Vector3(1.1f, 2.1f, 0), .06f, p.Timber);
            for (int i = -1; i <= 1; i += 2)
                AddBeam(root, "Fishing rack | post", center + new Vector3(i * 1.0f, 0, 0), center + new Vector3(i * 1.0f, 2.1f, 0), .06f, p.Timber);
            for (int i = 0; i < 8; i++)
                AddBeam(root, "Fishing rack | net cord " + i, center + new Vector3(-.9f + i * .25f, .3f, .05f),
                    center + new Vector3(-.9f + i * .25f, 1.9f, .05f), .012f, p.Canvas);
        }

        static void AddChainLink(Transform root, Palette p, Vector3 center, float width, float height)
        {
            AddBeam(root, "Fence | steel post A", center + new Vector3(-width * .5f, -height * .5f, 0), center + new Vector3(-width * .5f, height * .5f, 0), .055f, p.Rust);
            AddBeam(root, "Fence | steel post B", center + new Vector3(width * .5f, -height * .5f, 0), center + new Vector3(width * .5f, height * .5f, 0), .055f, p.Rust);
            AddBeam(root, "Fence | top rail", center + new Vector3(-width * .5f, height * .5f, 0), center + new Vector3(width * .5f, height * .5f, 0), .035f, p.Steel);
            for (int i = 0; i <= 16; i++)
            {
                float x = -width * .5f + width * i / 16f;
                AddBeam(root, "Fence | chain wire", center + new Vector3(x, -height * .5f, -.02f), center + new Vector3(x, height * .5f, -.02f), .009f, p.Steel);
            }
            for (int i = 0; i <= 10; i++)
            {
                float y = -height * .5f + height * i / 10f;
                AddBeam(root, "Fence | horizontal wire", center + new Vector3(-width * .5f, y, -.02f), center + new Vector3(width * .5f, y, -.02f), .009f, p.Steel);
            }
        }

        static void AddSandbag(Transform root, Palette p, Vector3 position)
        {
            var bag = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            bag.name = "Cover | salt-stained sandbag";
            bag.transform.SetParent(root, false);
            bag.transform.localPosition = position;
            bag.transform.localScale = new Vector3(.72f, .28f, .36f);
            bag.GetComponent<Renderer>().sharedMaterial = p.Canvas;
            UnityEngine.Object.DestroyImmediate(bag.GetComponent<Collider>());
        }

        static void AddFloodlight(Transform root, Palette p, Vector3 position)
        {
            AddBeam(root, "Floodlight | steel pole", position, position + Vector3.up * 2.5f, .055f, p.Rust);
            AddBox(root, "Floodlight | weather hood", position + Vector3.up * 2.55f, new Vector3(.5f, .24f, .32f), p.Steel);
            AddBox(root, "Floodlight | frosted lens", position + new Vector3(0, 2.5f, -.17f), new Vector3(.34f, .13f, .035f), p.Glass);
        }

        static void AddAntenna(Transform root, Palette p, Vector3 basePosition, float height)
        {
            AddBeam(root, "Antenna | galvanized mast", basePosition, basePosition + Vector3.up * height, .055f, p.Steel);
            AddBeam(root, "Antenna | cross arm", basePosition + Vector3.up * height * .68f + Vector3.left * .7f,
                basePosition + Vector3.up * height * .68f + Vector3.right * .7f, .035f, p.Rust);
            for (int i = 0; i < 3; i++)
                AddBeam(root, "Antenna | guy wire " + i, basePosition + Vector3.up * height * .5f,
                    basePosition + new Vector3(Mathf.Cos(i * 2.1f) * 1.3f, .15f, Mathf.Sin(i * 2.1f) * 1.3f), .012f, p.Steel);
        }

        static void AddSolarPanel(Transform root, Palette p, Vector3 position)
        {
            AddBox(root, "Solar | weathered photovoltaic panel", position, new Vector3(2.2f, .09f, 1.25f), p.Glass, new Vector3(18, 0, 0));
            for (int i = 0; i < 5; i++)
                AddBox(root, "Solar | cell divider " + i, position + new Vector3(-.9f + i * .45f, .055f, 0),
                    new Vector3(.025f, .02f, 1.18f), p.Steel, new Vector3(18, 0, 0));
        }

        static void AddLadder(Transform root, Palette p, Vector3 position, float height)
        {
            AddBeam(root, "Ladder | left rail", position, position + Vector3.up * height, .055f, p.Rust);
            AddBeam(root, "Ladder | right rail", position + Vector3.right * .48f, position + Vector3.right * .48f + Vector3.up * height, .055f, p.Rust);
            int steps = Mathf.RoundToInt(height / .32f);
            for (int i = 1; i < steps; i++)
                AddBeam(root, "Ladder | rung " + i, position + Vector3.up * (i * .32f),
                    position + Vector3.right * .48f + Vector3.up * (i * .32f), .035f, p.Steel);
        }

        static void AddCable(Transform root, Palette p, Vector3 a, Vector3 b)
        {
            Vector3 mid = Vector3.Lerp(a, b, .5f) + Vector3.down * .28f;
            AddBeam(root, "Cable | sagging black service line", a, mid, .025f, p.Rubber);
            AddBeam(root, "Cable | sagging black service line", mid, b, .025f, p.Rubber);
        }

        static void AddPipe(Transform root, Palette p, Vector3 a, Vector3 b, float radius)
        {
            AddBeam(root, "Pipe | salt-corroded conduit", a, b, radius, p.Rust);
            AddBox(root, "Pipe | clamp", Vector3.Lerp(a, b, .35f), new Vector3(radius * 3f, .06f, radius * 3f), p.Steel);
            AddBox(root, "Pipe | clamp", Vector3.Lerp(a, b, .72f), new Vector3(radius * 3f, .06f, radius * 3f), p.Steel);
        }

        static void AddCrate(Transform root, Palette p, Vector3 position, float size)
        {
            AddBox(root, "Prop | battered fish crate", position, new Vector3(size, size, size), p.Timber);
            for (int i = 0; i < 4; i++)
                AddBox(root, "Prop | crate slat " + i, position + new Vector3(-size * .4f + i * size * .27f, size * .18f, -size * .51f),
                    new Vector3(.055f, size * .75f, .04f), p.Plaster);
        }

        static void AddCylinder(Transform root, string name, Vector3 position, Vector3 scale, Material material)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(root, false);
            go.transform.localPosition = position; go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static void AddBeam(Transform root, string name, Vector3 a, Vector3 b, float radius, Material material)
        {
            Vector3 delta = b - a;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = name; go.transform.SetParent(root, false);
            go.transform.localPosition = (a + b) * .5f;
            go.transform.localRotation = Quaternion.FromToRotation(Vector3.up, delta.normalized);
            go.transform.localScale = new Vector3(radius * 2f, delta.magnitude * .5f, radius * 2f);
            go.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static void AddBox(Transform root, string name, Vector3 position, Vector3 size, Material material, Vector3 rotation = default)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name; go.transform.SetParent(root, false);
            go.transform.localPosition = position; go.transform.localScale = size; go.transform.localEulerAngles = rotation;
            go.GetComponent<Renderer>().sharedMaterial = material;
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
        }

        static Palette BuildPalette()
        {
            var p = new Palette();
            p.Concrete = CreatePbr("M_RB_Concrete_SaltStained", new Color(.30f, .31f, .29f), 0f, .16f, 21, "concrete");
            p.Plaster = CreatePbr("M_RB_Plaster_WetLime", new Color(.34f, .33f, .29f), 0f, .13f, 22, "plaster");
            p.Timber = CreatePbr("M_RB_Timber_SaltWeathered", new Color(.24f, .18f, .12f), 0f, .2f, 23, "wood");
            p.Steel = CreatePbr("M_RB_Steel_Galvanized", new Color(.15f, .18f, .18f), .68f, .28f, 24, "steel");
            p.Rust = CreatePbr("M_RB_Steel_Oxidized", new Color(.24f, .095f, .045f), .42f, .2f, 25, "rust");
            p.Glass = CreatePbr("M_RB_Glass_Smoked", new Color(.035f, .07f, .075f), .18f, .72f, 26, "glass");
            p.Canvas = CreatePbr("M_RB_Canvas_Soaked", new Color(.22f, .22f, .16f), 0f, .08f, 27, "canvas");
            p.Olive = CreatePbr("M_RB_Polymer_Olive", new Color(.12f, .16f, .12f), .08f, .28f, 28, "polymer");
            p.Signal = CreatePbr("M_RB_SignalPaint_Faded", new Color(.42f, .13f, .07f), .08f, .2f, 29, "paint");
            p.Rubber = CreatePbr("M_RB_Rubber_Black", new Color(.035f, .04f, .038f), 0f, .12f, 30, "rubber");
            p.Dark = CreatePbr("M_RB_DarkCavity", new Color(.018f, .022f, .02f), 0f, .04f, 31, "dark");
            return p;
        }

        static Material CreatePbr(string name, Color tint, float metallic, float smoothness, int seed, string pattern)
        {
            string materialPath = MaterialRoot + "/" + name + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader) shader = Shader.Find("Standard");
            if (!material)
            {
                material = new Material(shader) { name = name, enableInstancing = true };
                AssetDatabase.CreateAsset(material, materialPath);
            }
            string basePath = TextureRoot + "/" + name + "_Base.png";
            string normalPath = TextureRoot + "/" + name + "_Normal.png";
            string maskPath = TextureRoot + "/" + name + "_Mask.png";
            Texture2D baseMap = LoadOrCreateTexture(basePath, tint, seed, pattern, false);
            Texture2D normalMap = LoadOrCreateTexture(normalPath, tint, seed, pattern, true);
            Texture2D maskMap = LoadOrCreateMaskTexture(maskPath, metallic, smoothness, seed, pattern);
            material.color = Color.white;
            if (material.HasProperty("_BaseColor")) material.SetColor("_BaseColor", Color.white);
            if (material.HasProperty("_BaseMap")) material.SetTexture("_BaseMap", baseMap);
            if (material.HasProperty("_MainTex")) material.SetTexture("_MainTex", baseMap);
            if (material.HasProperty("_BumpMap")) material.SetTexture("_BumpMap", normalMap);
            if (material.HasProperty("_BumpScale")) material.SetFloat("_BumpScale", pattern == "glass" ? .12f : .65f);
            if (material.HasProperty("_MetallicGlossMap")) material.SetTexture("_MetallicGlossMap", maskMap);
            if (material.HasProperty("_Metallic")) material.SetFloat("_Metallic", 1f);
            if (material.HasProperty("_Smoothness")) material.SetFloat("_Smoothness", smoothness);
            if (material.HasProperty("_OcclusionStrength")) material.SetFloat("_OcclusionStrength", .65f);
            material.enableInstancing = true;
            if (normalMap) material.EnableKeyword("_NORMALMAP");
            if (maskMap) material.EnableKeyword("_METALLICSPECGLOSSMAP");
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D LoadOrCreateMaskTexture(string path, float metallic, float smoothness, int seed, string pattern)
        {
            Texture2D loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (loaded) return loaded;
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true, true)
            { name = Path.GetFileNameWithoutExtension(path), wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            var pixels = new Color[TextureSize * TextureSize];
            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float u = x / (float)TextureSize, v = y / (float)TextureSize;
                float noise = Mathf.PerlinNoise(u * 18f + seed * .23f, v * 18f - seed * .41f);
                float fine = Mathf.PerlinNoise(u * 93f - seed * .13f, v * 93f + seed * .37f);
                float corrosion = pattern == "rust" || pattern == "steel"
                    ? Mathf.SmoothStep(.42f, .8f, noise * .7f + fine * .3f) : 0f;
                float metal = Mathf.Clamp01(metallic * (1f - corrosion * .72f));
                float gloss = Mathf.Clamp01(smoothness * (.72f + noise * .2f + fine * .08f));
                pixels[y * TextureSize + x] = new Color(metal, 0f, 0f, gloss);
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.maxTextureSize = TextureSize;
                importer.textureType = TextureImporterType.Default;
                importer.sRGBTexture = false;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static Texture2D LoadOrCreateTexture(string path, Color tint, int seed, string pattern, bool normal)
        {
            Texture2D loaded = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (loaded) return loaded;
            var texture = new Texture2D(TextureSize, TextureSize, TextureFormat.RGBA32, true, normal)
            { name = Path.GetFileNameWithoutExtension(path), wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear };
            var pixels = new Color[TextureSize * TextureSize];
            var heights = new float[pixels.Length];
            var variations = new float[pixels.Length];
            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                float u = x / (float)TextureSize, v = y / (float)TextureSize;
                float broad = Mathf.PerlinNoise(u * 7f + seed, v * 7f - seed * .31f);
                float fine = Mathf.PerlinNoise(u * 47f + seed * .17f, v * 47f + seed * .53f);
                float micro = Mathf.PerlinNoise(u * 151f - seed * .11f, v * 151f + seed * .29f);
                float streak = Mathf.Sin((v * 175f + broad * 4.2f) * Mathf.PI) * .035f;
                int i = y * TextureSize + x;
                heights[i] = broad * .5f + fine * .32f + micro * .18f + streak;
                float variation = .72f + broad * .26f + fine * .12f + (micro - .5f) * .08f;
                if (pattern == "rust" || pattern == "steel")
                {
                    float corrosion = Mathf.SmoothStep(.53f, .82f, broad * .7f + fine * .3f);
                    variation *= 1f - corrosion * .24f;
                }
                if (pattern == "wood") variation *= .84f + Mathf.Pow(Mathf.Abs(Mathf.Sin(u * 95f + broad * 6f)), 5f) * .18f;
                variations[i] = variation;
            }
            for (int y = 0; y < TextureSize; y++)
            for (int x = 0; x < TextureSize; x++)
            {
                int i = y * TextureSize + x;
                if (normal)
                {
                    int left = y * TextureSize + (x + TextureSize - 1) % TextureSize;
                    int right = y * TextureSize + (x + 1) % TextureSize;
                    int down = ((y + TextureSize - 1) % TextureSize) * TextureSize + x;
                    int up = ((y + 1) % TextureSize) * TextureSize + x;
                    Vector3 n = new Vector3(-(heights[right] - heights[left]) * 12f,
                        -(heights[up] - heights[down]) * 12f, 1f).normalized;
                    pixels[i] = new Color(n.x * .5f + .5f, n.y * .5f + .5f, n.z * .5f + .5f, 1f);
                }
                else pixels[i] = new Color(tint.r * variations[i], tint.g * variations[i], tint.b * variations[i], 1f);
            }
            texture.SetPixels(pixels);
            texture.Apply(true, false);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Trilinear;
                importer.mipmapEnabled = true;
                importer.textureCompression = TextureImporterCompression.Compressed;
                importer.maxTextureSize = TextureSize;
                importer.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.sRGBTexture = !normal;
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        static void DestroyChildrenNamed(Transform parent, params string[] names)
        {
            var set = new HashSet<string>(names, StringComparer.Ordinal);
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Transform child = parent.GetChild(i);
                if (set.Contains(child.name)) UnityEngine.Object.DestroyImmediate(child.gameObject);
            }
        }

        static void MarkStatic(Transform root)
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!renderer) continue;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,
                    StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic);
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.BlendProbes;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.BlendProbes;
                foreach (var material in renderer.sharedMaterials)
                    if (material) material.enableInstancing = true;
            }
        }

        static void EnsureFolders()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder("Assets/Resources/World");
            EnsureFolder("Assets/Resources/World/RedBay");
            EnsureFolder(AssetRoot);
            EnsureFolder(MaterialRoot);
            EnsureFolder(TextureRoot);
            EnsureFolder(MeshRoot);
            EnsureFolder(PrefabRoot);
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace("\\", "/");
            string folder = Path.GetFileName(path);
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folder);
        }
    }
}
#endif
