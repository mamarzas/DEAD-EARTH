using UnityEngine;
using UnityEngine.Rendering;
using DeadEarth.Story;
using Object = UnityEngine.Object;

namespace DeadEarth.World
{
    /// <summary>
    /// Distinct non-colliding visual landmarks for each later campaign mission.
    /// Traversal, objective triggers and NavMesh remain owned by the shared runtime.
    /// </summary>
    public static class CampaignMissionWorldBlockout
    {
        public static void Build(Transform parent, Material material, string missionId, CampaignMissionWorldProfile profile)
        {
            if (!parent || string.IsNullOrEmpty(missionId) || missionId == "01-01") return;
            Transform root = new GameObject("Mission landmark blockout - " + missionId).transform;
            root.SetParent(parent, false);
            if (profile != null && profile.applyRuntimeScale)
                root.localScale = new Vector3(profile.ScaleX, 1f, profile.ScaleZ);

            switch (missionId)
            {
                case "01-02":
                    Tree(root,material,"Woods west A",-15,54,7);
                    Tree(root,material,"Woods east A",15,76,8);
                    Tree(root,material,"Woods west B",-15,142,8);
                    Tree(root,material,"Woods east B",15,194,8);
                    Tree(root,material,"Woods west C",-15,232,7);
                    Hut(root,material,new Vector3(-12,1.5f,185),"Remote field hut");
                    break;

                case "01-03":
                    Box(root,material,"Canyon river shelf",new Vector3(14,-.02f,154),new Vector3(5,.08f,205));
                    Box(root,material,"West canyon ridge",new Vector3(-15,1.5f,154),new Vector3(3,3,200));
                    Pillar(root,material,"Cave portal left",new Vector3(-5,2.1f,108),.7f,4.2f);
                    Pillar(root,material,"Cave portal right",new Vector3(1.5f,2.1f,108),.7f,4.2f);
                    Box(root,material,"Cave portal lintel",new Vector3(-1.75f,4.15f,108),new Vector3(8.5f,1.1f,1.7f));
                    Boulder(root,material,"Canyon boulder north",new Vector3(13,1.5f,72),new Vector3(4,3,5));
                    Boulder(root,material,"Canyon boulder south",new Vector3(12,1.4f,218),new Vector3(5,2.8f,4));
                    break;

                case "02-01":
                    Box(root,material,"Ridge spine west",new Vector3(-15,1.6f,150),new Vector3(3,3.2f,180));
                    Box(root,material,"Ridge spine east",new Vector3(15,1.4f,150),new Vector3(3,2.8f,150));
                    Box(root,material,"Lookout platform",new Vector3(12,3.4f,154),new Vector3(7,.45f,8));
                    Pillar(root,material,"Lookout tower leg west",new Vector3(9,2.3f,151),.28f,4.6f);
                    Pillar(root,material,"Lookout tower leg east",new Vector3(15,2.3f,151),.28f,4.6f);
                    Box(root,material,"Lookout observation deck",new Vector3(12,5.4f,151),new Vector3(5,.35f,4));
                    Pillar(root,material,"Signal mast",new Vector3(12,8.2f,151),.18f,5.2f);
                    break;

                case "02-02":
                    Box(root,material,"Convoy lane island",new Vector3(0,.08f,146),new Vector3(7,.16f,170));
                    Box(root,material,"Transport trailer one",new Vector3(-13,1.5f,93),new Vector3(7,3,12));
                    Box(root,material,"Transport trailer roof one",new Vector3(-13,3.1f,93),new Vector3(7.5f,.25f,12.5f));
                    Box(root,material,"Transport trailer two",new Vector3(13,1.5f,202),new Vector3(7,3,12));
                    Box(root,material,"Transport trailer roof two",new Vector3(13,3.1f,202),new Vector3(7.5f,.25f,12.5f));
                    Box(root,material,"Abandoned vehicle chassis A",new Vector3(-12,.7f,239),new Vector3(5,1.4f,8));
                    Box(root,material,"Abandoned vehicle chassis B",new Vector3(12,.7f,60),new Vector3(5,1.4f,8));
                    break;

                case "02-03":
                    Box(root,material,"Relay service plinth",new Vector3(-13,.4f,151),new Vector3(8,.8f,8));
                    Pillar(root,material,"Primary relay mast",new Vector3(-13,8.5f,151),.3f,17);
                    Pillar(root,material,"Secondary relay mast",new Vector3(-9,6.1f,151),.18f,12.2f);
                    Pillar(root,material,"Dish support",new Vector3(-13,10.2f,151),.12f,4.6f,new Vector3(0,0,22));
                    Dish(root,material,"Relay dish",new Vector3(-13,12.4f,151),new Vector3(4.5f,.6f,4.5f));
                    Hut(root,material,new Vector3(13,1.5f,194),"Relay equipment shelter");
                    break;

                case "03-01":
                    Box(root,material,"Blacksite west perimeter",new Vector3(-15,2.1f,150),new Vector3(1.1f,4.2f,180));
                    Box(root,material,"Blacksite east perimeter",new Vector3(15,2.1f,150),new Vector3(1.1f,4.2f,180));
                    Box(root,material,"Checkpoint crossbar",new Vector3(0,4.2f,82),new Vector3(16,.6f,.7f));
                    Pillar(root,material,"Checkpoint west post",new Vector3(-7.5f,2.1f,82),.45f,4.2f);
                    Pillar(root,material,"Checkpoint east post",new Vector3(7.5f,2.1f,82),.45f,4.2f);
                    Hut(root,material,new Vector3(-12,1.6f,222),"Blacksite guard station");
                    break;

                case "03-02":
                    for (int i=0;i<4;i++)
                    {
                        float z=82+i*42;
                        Box(root,material,"Archive rack west "+i,new Vector3(-13,1.65f,z),new Vector3(3,3.3f,7));
                        Box(root,material,"Archive rack east "+i,new Vector3(13,1.65f,z+15),new Vector3(3,3.3f,7));
                    }
                    Box(root,material,"Archive control desk",new Vector3(0,1.1f,186),new Vector3(5,2.2f,2));
                    Pillar(root,material,"Archive conduit support A",new Vector3(-10,3.4f,151),.16f,6.8f);
                    Pillar(root,material,"Archive conduit support B",new Vector3(10,3.4f,151),.16f,6.8f);
                    break;

                case "03-03":
                    Box(root,material,"Isolation room west wall",new Vector3(-13,1.7f,155),new Vector3(.35f,3.4f,24));
                    Box(root,material,"Isolation room north wall",new Vector3(-7,1.7f,167),new Vector3(12,.35f,24));
                    Box(root,material,"Observation window frame",new Vector3(-7,2.1f,155),new Vector3(.4f,1.3f,5));
                    Box(root,material,"Lab examination table",new Vector3(5,1.15f,154),new Vector3(5,.7f,2));
                    Box(root,material,"Lab equipment bank",new Vector3(14,1.8f,204),new Vector3(4,3.6f,8));
                    Box(root,material,"Lab extraction canopy",new Vector3(0,3.8f,247),new Vector3(13,.3f,4));
                    Pillar(root,material,"Lab indicator column west",new Vector3(-6,2.4f,247),.22f,4.8f);
                    Pillar(root,material,"Lab indicator column east",new Vector3(6,2.4f,247),.22f,4.8f);
                    break;

                case "04-01":
                    Hut(root,material,new Vector3(-13,1.8f,151),"Command bunker");
                    Pillar(root,material,"Command mast",new Vector3(13,6.4f,151),.22f,12.8f);
                    Box(root,material,"Command archive container",new Vector3(13,1.5f,205),new Vector3(6,3,9));
                    Box(root,material,"Cross-lane security barrier",new Vector3(0,1.1f,231),new Vector3(15,2.2f,.5f));
                    Pillar(root,material,"Command floodlight pole",new Vector3(-15,4.1f,228),.18f,8.2f);
                    break;

                case "04-02":
                    Boulder(root,material,"Ravine boulder west",new Vector3(-14,2,101),new Vector3(5,4,8));
                    Boulder(root,material,"Ravine boulder east",new Vector3(14,2,207),new Vector3(5,4,8));
                    Box(root,material,"Hidden transmitter plinth",new Vector3(13,.55f,154),new Vector3(5,1.1f,5));
                    Pillar(root,material,"Hidden transmitter mast",new Vector3(13,5.6f,154),.2f,11.2f);
                    Dish(root,material,"Radar dish face",new Vector3(13,9.3f,154),new Vector3(4.3f,.55f,4.3f));
                    Hut(root,material,new Vector3(-13,1.5f,237),"Ravine survey shelter");
                    break;

                case "04-03":
                    Box(root,material,"Fort west parapet",new Vector3(-15,2.2f,151),new Vector3(1.2f,4.4f,90));
                    Box(root,material,"Fort east parapet",new Vector3(15,2.2f,151),new Vector3(1.2f,4.4f,90));
                    Box(root,material,"Fort south wall",new Vector3(0,2.2f,108),new Vector3(30,4.4f,1.2f));
                    Box(root,material,"Fort north wall",new Vector3(0,2.2f,194),new Vector3(30,4.4f,1.2f));
                    Box(root,material,"Fort west tower",new Vector3(-13,4.2f,108),new Vector3(4,8,4));
                    Box(root,material,"Fort east tower",new Vector3(13,4.2f,194),new Vector3(4,8,4));
                    Pillar(root,material,"Fort flag mast",new Vector3(0,7,151),.16f,14);
                    break;

                case "05-01":
                    Box(root,material,"Core access platform",new Vector3(0,.35f,154),new Vector3(14,.7f,12));
                    Pillar(root,material,"Core pylon west",new Vector3(-12,5.8f,154),.8f,11.6f);
                    Pillar(root,material,"Core pylon east",new Vector3(12,5.8f,154),.8f,11.6f);
                    Pillar(root,material,"Core power column A",new Vector3(-12,4,220),.5f,8);
                    Pillar(root,material,"Core power column B",new Vector3(12,4,220),.5f,8);
                    Box(root,material,"Core lintel",new Vector3(0,8.5f,220),new Vector3(25,.65f,.8f));
                    Box(root,material,"Core access console",new Vector3(0,1.1f,74),new Vector3(5,2.2f,2));
                    break;

                case "05-02":
                    Box(root,material,"Transmission mast plinth",new Vector3(-13,.4f,151),new Vector3(8,.8f,8));
                    Pillar(root,material,"Transmission primary mast",new Vector3(-13,9,151),.28f,18);
                    Pillar(root,material,"Transmission side mast A",new Vector3(-9,6.2f,151),.14f,12.4f);
                    Pillar(root,material,"Transmission side mast B",new Vector3(-17,6.2f,151),.14f,12.4f);
                    Box(root,material,"Antenna crossbar",new Vector3(-13,8,151),new Vector3(8,.25f,.25f));
                    Hut(root,material,new Vector3(13,1.5f,199),"Upload terminal shelter");
                    Box(root,material,"Transmission platform",new Vector3(0,.3f,245),new Vector3(15,.6f,8));
                    break;

                case "05-03":
                    Pillar(root,material,"Final beacon west",new Vector3(-13,7,154),.75f,14);
                    Pillar(root,material,"Final beacon east",new Vector3(13,7,154),.75f,14);
                    Dish(root,material,"Final signal crown",new Vector3(0,8,154),new Vector3(14,1.1f,14));
                    Box(root,material,"Final chamber dais",new Vector3(0,.4f,154),new Vector3(18,.8f,14));
                    Box(root,material,"Extraction gantry crossbeam",new Vector3(0,6,260),new Vector3(18,.7f,1));
                    Pillar(root,material,"Extraction gantry west",new Vector3(-8.5f,3,260),.35f,6);
                    Pillar(root,material,"Extraction gantry east",new Vector3(8.5f,3,260),.35f,6);
                    break;
            }
        }

        private static GameObject Create(Transform root, Material material, PrimitiveType type,
            string name, Vector3 position, Vector3 scale, Vector3 rotation)
        {
            GameObject item=GameObject.CreatePrimitive(type);
            item.name=name;
            item.transform.SetParent(root,false);
            item.transform.localPosition=position;
            Vector3 parentScale = root.localScale;
            item.transform.localScale = new Vector3(
                scale.x / Mathf.Max(.001f, parentScale.x),
                scale.y,
                scale.z / Mathf.Max(.001f, parentScale.z));
            item.transform.localRotation=Quaternion.Euler(rotation);
            Collider collider=item.GetComponent<Collider>();
            if(collider) Object.Destroy(collider);
            MeshRenderer renderer=item.GetComponent<MeshRenderer>();
            if(renderer)
            {
                if(material) renderer.sharedMaterial=material;
                renderer.shadowCastingMode=ShadowCastingMode.Off;
                renderer.receiveShadows=false;
                renderer.lightProbeUsage=LightProbeUsage.Off;
                renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
            }
            return item;
        }

        private static void Box(Transform root,Material material,string name,Vector3 position,Vector3 size)
        {
            Create(root,material,PrimitiveType.Cube,name,position,size,Vector3.zero);
        }
        private static void Pillar(Transform root,Material material,string name,Vector3 position,float radius,float height,Vector3 rotation=default)
        {
            Create(root,material,PrimitiveType.Cylinder,name,position,new Vector3(radius,height*.5f,radius),rotation);
        }
        private static void Boulder(Transform root,Material material,string name,Vector3 position,Vector3 size)
        {
            Create(root,material,PrimitiveType.Sphere,name,position,size,Vector3.zero);
        }
        private static void Dish(Transform root,Material material,string name,Vector3 position,Vector3 size)
        {
            Create(root,material,PrimitiveType.Sphere,name,position,size,new Vector3(18,0,0));
        }
        private static void Tree(Transform root,Material material,string name,float x,float z,float height)
        {
            Pillar(root,material,name+" trunk",new Vector3(x,height*.5f,z),.42f,height);
            Boulder(root,material,name+" canopy",new Vector3(x,height+1.25f,z),new Vector3(3.1f,2.7f,3.1f));
        }
        private static void Hut(Transform root,Material material,Vector3 position,string name)
        {
            Box(root,material,name+" body",position,new Vector3(5,3,4.2f));
            Box(root,material,name+" roof",position+Vector3.up*1.65f,new Vector3(5.8f,.35f,4.8f));
            Pillar(root,material,name+" antenna",position+new Vector3(2.2f,3.6f,0),.12f,2.4f);
        }
    }
}
