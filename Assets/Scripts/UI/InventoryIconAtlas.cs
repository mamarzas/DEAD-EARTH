using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.UI
{
    /// <summary>Loads the generated 20-slot DEAD-EARTH inventory/evidence icon atlas.</summary>
    public static class InventoryIconAtlas
    {
        private const int CellSize = 128;
        private const int Columns = 5;
        private static readonly string[] Names =
        {
            "AmmoCrate","FieldCase","FuelDrum","Sandbag","Generator",
            "RelayTerminal","RadioMast","WaterJerrycan","MedicalCase","FieldStretcher",
            "RoadFlare","QuarantineSign","EvidenceLocker","CoastalBeacon","RadioHandset",
            "Compass","AccessCard","Respirator","BatteryPack","FieldMap"
        };
        private static readonly Dictionary<string,Sprite> Cache =
            new Dictionary<string,Sprite>(StringComparer.OrdinalIgnoreCase);
        private static Texture2D atlas;

        public static Sprite Load(string id)
        {
            if (string.IsNullOrWhiteSpace(id)) return null;
            if (Cache.TryGetValue(id,out Sprite cached)) return cached;
            if (atlas == null) atlas=Resources.Load<Texture2D>("Art/Inventory/DEAD_EARTH_InventoryAtlas");
            if (!atlas) return null;
            int index=Array.FindIndex(Names,n=>string.Equals(n,id,StringComparison.OrdinalIgnoreCase));
            if(index<0)return null;
            int rows = Mathf.CeilToInt(Names.Length / (float)Columns);
            int x=(index%Columns)*CellSize;
            int y=(rows-1-index/Columns)*CellSize;
            Sprite sprite=Sprite.Create(atlas,new Rect(x,y,CellSize,CellSize),new Vector2(.5f,.5f),100f);
            sprite.name="DE_Icon_"+Names[index];
            Cache[id]=sprite;
            return sprite;
        }

        /// <summary>Maps gameplay item IDs to the closest authored field-equipment pictogram.</summary>
        public static string ResolveItemIconId(string itemId)
        {
            if (string.IsNullOrWhiteSpace(itemId)) return "FieldCase";
            string id = itemId.Trim().ToLowerInvariant();
            if (id.Contains("water") || id.Contains("canteen")) return "WaterJerrycan";
            if (id.Contains("food") || id.Contains("ration")) return "FieldCase";
            if (id.Contains("med") || id.Contains("bandage") || id.Contains("painkiller")) return "MedicalCase";
            if (id.Contains("flare")) return "RoadFlare";
            if (id.Contains("ammo") || id.Contains("magazine")) return "AmmoCrate";
            if (id.Contains("fuel")) return "FuelDrum";
            if (id.Contains("radio") || id.Contains("signal")) return "RadioHandset";
            if (id.Contains("battery") || id.Contains("energy")) return "BatteryPack";
            if (id.Contains("map") || id.Contains("compass")) return id.Contains("compass") ? "Compass" : "FieldMap";
            if (id.Contains("card") || id.Contains("key")) return "AccessCard";
            if (id.Contains("respirator") || id.Contains("mask")) return "Respirator";
            if (id.Contains("evidence") || id.Contains("trace")) return "EvidenceLocker";
            if (id.Contains("generator")) return "Generator";
            if (id.Contains("relay")) return "RelayTerminal";
            return "FieldCase";
        }

        public static Sprite LoadForItem(string itemId) => Load(ResolveItemIconId(itemId));

        public static IReadOnlyList<string> AvailableIds => Names;
    }
}