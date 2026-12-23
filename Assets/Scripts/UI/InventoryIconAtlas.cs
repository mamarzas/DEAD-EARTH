using System;
using System.Collections.Generic;
using UnityEngine;

namespace DeadEarth.UI
{
    /// <summary>Loads the generated 20-slot DEAD-EARTH inventory/evidence icon atlas.</summary>
    public static class InventoryIconAtlas
    {
        private const int CellSize = 256;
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
            int x=(index%Columns)*CellSize;
            int y=(index/Columns)*CellSize;
            Sprite sprite=Sprite.Create(atlas,new Rect(x,y,CellSize,CellSize),new Vector2(.5f,.5f),100f);
            sprite.name="DE_Icon_"+Names[index];
            Cache[id]=sprite;
            return sprite;
        }

        public static IReadOnlyList<string> AvailableIds => Names;
    }
}