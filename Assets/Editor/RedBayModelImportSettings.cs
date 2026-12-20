using System;
using UnityEditor;
using UnityEngine;

namespace DeadEarth.Editor
{
    /// <summary>
    /// Keeps the Red Bay modular kit on predictable Unity units and bakes its
    /// static mesh colliders at import time instead of cooking every piece at runtime.
    /// </summary>
    public sealed class RedBayModelImportSettings : AssetPostprocessor
    {
        const string ModelsFolder = "Assets/Resources/Environment/RedBay/Models/";

        public override uint GetVersion() => 1;

        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith(ModelsFolder, StringComparison.Ordinal)) return;

            var importer = (ModelImporter)assetImporter;
            importer.globalScale = 1f;
            importer.useFileUnits = true;
            importer.importNormals = ModelImporterNormals.Import;
            importer.importAnimation = false;
            importer.importCameras = false;
            importer.importLights = false;
            importer.addCollider = true;
        }
    }
}
