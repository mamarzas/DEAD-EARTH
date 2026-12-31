using System;

namespace DeadEarth.Combat
{
    public enum EnemyTacticalAction { HoldAndFire, MoveToCover, Flank, Advance, Retreat }
    public enum EnemyHitRegion { Head, Torso, Arm, Leg }
}

namespace UnityEngine
{
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x=x; this.y=y; }
        public static Vector2 zero => new Vector2(0f,0f);
        public float sqrMagnitude => x*x+y*y;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public static Vector2 ClampMagnitude(Vector2 value,float max)
        {
            float sq=value.sqrMagnitude;
            if(sq<=max*max)return value;
            float scale=max/MathF.Sqrt(sq);
            return new Vector2(value.x*scale,value.y*scale);
        }
        public static bool operator ==(Vector2 a,Vector2 b)=>a.x==b.x&&a.y==b.y;
        public static bool operator !=(Vector2 a,Vector2 b)=>!(a==b);
        public override bool Equals(object o)=>o is Vector2 v&&this==v;
        public override int GetHashCode()=>HashCode.Combine(x,y);
    }

    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 zero=>new Vector3(0f,0f,0f);
        public static Vector3 up=>new Vector3(0f,1f,0f);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public float magnitude=>MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized=>magnitude>1e-12f?this/magnitude:zero;
        public void Normalize()
        {
            float m=magnitude;
            if(m>1e-12f){x/=m;y/=m;z/=m;}else{x=0f;y=0f;z=0f;}
        }
        public static Vector3 operator +(Vector3 a,Vector3 b)=>new Vector3(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a,float b)=>new Vector3(a.x*b,a.y*b,a.z*b);
        public static Vector3 operator /(Vector3 a,float b)=>new Vector3(a.x/b,a.y/b,a.z/b);
        public static float Distance(Vector3 a,Vector3 b)=>(a-b).magnitude;
        public static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
        public static bool operator ==(Vector3 a,Vector3 b)=>a.x==b.x&&a.y==b.y&&a.z==b.z;
        public static bool operator !=(Vector3 a,Vector3 b)=>!(a==b);
        public override bool Equals(object o)=>o is Vector3 v&&this==v;
        public override int GetHashCode()=>HashCode.Combine(x,y,z);
    }

    public sealed class Transform
    {
        public Vector3 position;
        public Vector3 InverseTransformDirection(Vector3 value)=>value;
        public static implicit operator bool(Transform value)=>value!=null;
    }

    public static class Mathf
    {
        public const float PI=MathF.PI;
        public const float Rad2Deg=180f/MathF.PI;
        public const float Deg2Rad=MathF.PI/180f;
        public static float Clamp(float v,float min,float max)=>Math.Clamp(v,min,max);
        public static float Clamp01(float v)=>Clamp(v,0f,1f);
        public static float Max(float a,float b)=>MathF.Max(a,b);
        public static float Min(float a,float b)=>MathF.Min(a,b);
        public static float Abs(float v)=>MathF.Abs(v);
        public static float Exp(float v)=>MathF.Exp(v);
        public static float Lerp(float a,float b,float t)=>a+(b-a)*Clamp01(t);
        public static float Sin(float v)=>MathF.Sin(v);
        public static float Cos(float v)=>MathF.Cos(v);
        public static float Atan2(float y,float x)=>MathF.Atan2(y,x);
        public static float DeltaAngle(float current,float target)
        {
            float delta=Repeat(target-current,360f);
            if(delta>180f)delta-=360f;
            return delta;
        }
        private static float Repeat(float t,float length)=>Clamp(t-MathF.Floor(t/length)*length,0f,length);
    }
}