// Runs the actual adapter and CameraInput sources against engine substitutes.
// Verifies reference/allowlist contracts; does not emulate Unity or the native UI.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using CS2RealWalkingG1Bridge;
using FirstPersonCameraContinued;
using FirstPersonCameraContinued.DataModels;
using FirstPersonCameraContinued.Enums;
using FirstPersonCameraContinued.MonoBehaviours;
using FirstPersonCameraContinued.Systems;
using Game.Input;
using Unity.Entities;
using UnityEngine;
using UnityEngine.InputSystem;

internal static class Harness
{
    private static int _checks;
    private static void Check(bool ok,string message) { if(!ok) throw new Exception(message); _checks++; }
    private static bool Read(out Vector3 p,out float h)
    { return ExistingFpcAdapter.TryGetFreeCamera(out p,out _,out h,out _); }
    public static void Main()
    {
        var owned=new FirstPersonCameraController();
        var system=new FirstPersonCameraSystem { ExistingController=owned };
        var world=new World { CameraSystem=system };
        World.DefaultGameObjectInjectionWorld=world;
        for(int i=0;i<100;i++) Check(Read(out _,out _),"owner read");
        Check(UnityEngine.Object.FindCalls==0,"owned reference never searches globally");
        owned.transform.position=new Vector3(2,7,9); owned.Model.HeightOffset=4;
        Check(Read(out var position,out var height) && position.y==7 && position.x==2 && height==4,"position and height read live");
        owned.transform.forward=new Vector3(3,4,0);
        Check(ExistingFpcAdapter.TryGetFreeCamera(out _,out var forward,out _,out _) && forward.x==1 && forward.y==0,"transform direction read live");
        owned.Model.Mode=CameraMode.Disabled; Check(!Read(out _,out _),"exit mode read live");
        owned.Model.Mode=CameraMode.Manual; Check(Read(out _,out _),"reentry uses owner");
        RWWalkState.Mode=RWTravelMode.Free; Check(Read(out _,out _),"free flight reads owner");
        RWWalkState.Mode=RWTravelMode.Navigation; Check(Read(out _,out _),"navigation reads owner");
        owned.Model.Mode=CameraMode.Follow; Check(!Read(out _,out _),"follow rejected by adapter");
        UnityEngine.Object.Destroy(owned);
        var replacement=new FirstPersonCameraController(); system.ExistingController=replacement;
        Check(Read(out _,out _) && UnityEngine.Object.FindCalls==0,"owner recreation needs no global search");
        system.ExistingController=null;
        var fallback=new FirstPersonCameraController(); UnityEngine.Object.FindResult=fallback;
        Check(Read(out _,out _) && UnityEngine.Object.FindCalls==1,"compatibility fallback searches once");
        for(int i=0;i<100;i++) Check(Read(out _,out _),"fallback hit");
        Check(UnityEngine.Object.FindCalls==1,"valid fallback avoids repeated search");
        fallback.transform.position=new Vector3(8,12,1); fallback.Model.HeightOffset=-2;
        Check(Read(out position,out height) && position.y==12 && height==-2,"fallback data is not cached");
        UnityEngine.Object.Destroy(fallback); UnityEngine.Object.FindResult=new FirstPersonCameraController();
        Check(Read(out _,out _) && UnityEngine.Object.FindCalls==2,"destroyed Unity reference reacquired");
        World.DefaultGameObjectInjectionWorld=new World(); UnityEngine.Object.FindResult=new FirstPersonCameraController();
        Check(Read(out _,out _) && UnityEngine.Object.FindCalls==3,"world change invalidates fallback");
        World.DefaultGameObjectInjectionWorld.IsCreated=false;
        Check(!Read(out _,out _) && UnityEngine.Object.FindCalls==3,"disposed world rejected without searching");
        World.DefaultGameObjectInjectionWorld=new World(); UnityEngine.Object.FindResult=null;
        Check(!Read(out _,out _),"missing component fails safely");
        UnityEngine.Object.FindResult=new FirstPersonCameraController();
        Check(Read(out _,out _),"missing component can recover next call");

        var map=new ProxyActionMap();
        foreach(string name in new[]{"Speed 1","Speed 2","Speed 3","Pause Simulation","Resume Simulation","Bulldozer","Other"})
            map.actions[name]=new ProxyAction { Binding=name.Contains("Simulation")?"<Keyboard>/space":"custom" };
        InputManager.instance=new InputManager { Map=map };
        var model=new CameraDataModel(); var input=new CameraInput(model); input.Enable();
        Check(!map.actions["Pause Simulation"].Blocked && !map.actions["Resume Simulation"].Blocked,"both native pause actions pass barrier");
        Check(map.actions["Bulldozer"].Blocked && map.actions["Other"].Blocked,"other native shortcuts remain blocked");
        Check(!map.actions["Speed 1"].Blocked && !map.actions["Speed 3"].Blocked,"existing speed shortcuts preserved");
        var actions=(List<InputAction>)typeof(CameraInput).GetField("_actions",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(input);
        Check(actions.All(a=>!a.Binding.Contains("space") && !a.Name.Contains("Pause")),"no independent pause handler or Space flight binding");
        Check(map.actions["Pause Simulation"].Binding=="<Keyboard>/space","native bindings not rewritten");
        map.actions["Pause Simulation"].Binding=map.actions["Resume Simulation"].Binding="<Keyboard>/p";
        Check(!map.actions["Pause Simulation"].Blocked && !map.actions["Resume Simulation"].Blocked,"custom native bindings remain unblocked");
        var move=actions.Single(a=>a.Name=="RW_Movement"); var look=actions.Single(a=>a.Name=="RW_MouseLook");
        move.Perform(new Vector2(1,0)); look.Perform(new Vector2(3,2));
        Check(model.Movement.x==1 && model.Look.x==3,"movement and look remain active independently of simulation");
        move.Cancel();look.Cancel();Check(model.Movement.x==0 && model.Look.x==0,"release still clears movement/look");
        Check(actions.Single(a=>a.Name=="RW_HeightUp").Binding=="<Keyboard>/r" && actions.Single(a=>a.Name=="RW_HeightDown").Binding=="<Keyboard>/f","flight height bindings preserved");
        input.Toggle();Check(map.actions.Values.All(a=>!a.Blocked),"exit disposes input barrier");
        input.Enable();Check(!map.actions["Resume Simulation"].Blocked && map.actions["Other"].Blocked,"reentry recreates correct barrier");
        actions.Single(a=>a.Name=="RW_Exit").Perform(0);
        Check(map.actions.Values.All(a=>!a.Blocked),"Escape disposes barrier");
        Console.WriteLine("PASS: "+_checks+" release reference/input contract checks (engine substitutes, not in-game validation)");
    }
}
namespace UnityEngine
{
    public class Object
    {
        public bool Destroyed;
        public static int FindCalls; public static Object FindResult;
        public static Object FindObjectOfType(Type type) { FindCalls++;return FindResult; }
        public static void Destroy(Object value) { value.Destroyed=true; }
        public static bool operator ==(Object a,Object b) => (ReferenceEquals(a,null)||a.Destroyed)?(ReferenceEquals(b,null)||b.Destroyed):ReferenceEquals(a,b);
        public static bool operator !=(Object a,Object b) => !(a==b);
        public override bool Equals(object value)=>ReferenceEquals(this,value);
        public override int GetHashCode()=>base.GetHashCode();
    }
    public class Component:Object { public Transform transform=new Transform(); }
    public class Transform { public Vector3 position,forward=new Vector3(0,0,1); }
    public struct Vector3
    {
        public float x,y,z; public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 forward=>new Vector3(0,0,1);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public void Normalize(){float length=(float)Math.Sqrt(sqrMagnitude);x/=length;y/=length;z/=length;}
    }
    public struct Vector2 { public float x,y; public Vector2(float x,float y){this.x=x;this.y=y;} }
}
namespace Unity.Entities
{
    public struct Entity { public int Id; public static Entity Null=>default; public static bool operator ==(Entity a,Entity b)=>a.Id==b.Id;public static bool operator !=(Entity a,Entity b)=>a.Id!=b.Id;public override bool Equals(object o)=>o is Entity e&&e==this;public override int GetHashCode()=>Id; }
    public class World
    {
        public static World DefaultGameObjectInjectionWorld;public bool IsCreated=true;public FirstPersonCameraSystem CameraSystem;
        public T GetExistingSystemManaged<T>() where T:class => CameraSystem as T;
    }
}
namespace Unity.Mathematics
{
    public struct float2 {public float x,y;public static float2 zero=>default;public static implicit operator float2(Vector2 v)=>new float2{x=v.x,y=v.y};}
}
namespace FirstPersonCameraContinued.DataModels
{
    public class CameraDataModel
    {
        public CameraMode Mode {get;set;}=CameraMode.Manual;
        public Entity FollowEntity; public Unity.Mathematics.float2 Movement,Look,PositionFollowOffset;
        public float HeightOffset {get;set;} public bool IsSprinting,IsTransitioningIn,IsTransitioningOut;
    }
}
namespace FirstPersonCameraContinued.MonoBehaviours
{
    public class FirstPersonCameraController:Component
    { private CameraDataModel _model=new CameraDataModel();public CameraDataModel Model=>_model;public CameraMode GetMode()=>_model.Mode; }
}
namespace FirstPersonCameraContinued.Systems
{ public class FirstPersonCameraSystem {public FirstPersonCameraController ExistingController {get;set;}} }
namespace UnityEngine.InputSystem
{
    public class InputAction
    {
        public string Name,Binding;public bool Enabled;public event Action<Context> performed,canceled;
        public InputAction(string name,string binding){Name=name;Binding=binding;}
        public InputAction AddCompositeBinding(string value)=>this;public InputAction With(string part,string path)=>this;
        public void Enable(){Enabled=true;}public void Disable(){Enabled=false;}
        public void Perform(object value){if(Enabled)performed?.Invoke(new Context{Value=value});}
        public void Cancel(){canceled?.Invoke(new Context());}
        public struct Context {public object Value;public T ReadValue<T>()=>Value is T t?t:default;}
    }
    public class Key {public bool isPressed;}
    public class Keyboard {public static Keyboard current=new Keyboard();public Key altKey=new Key();}
}
namespace Game.Input
{
    public class ProxyAction {public bool Blocked;public string Binding;}
    public class ProxyActionMap {public Dictionary<string,ProxyAction> actions=new Dictionary<string,ProxyAction>();}
    public class InputManager {public enum DeviceType{Keyboard=1,Gamepad=2}public static InputManager instance;public ProxyActionMap Map;public ProxyActionMap FindActionMap(string name)=>Map;}
    public class InputBarrier:IDisposable
    {
        private List<ProxyAction> _actions;public bool blocked{set{foreach(var action in _actions)action.Blocked=value;}}
        public InputBarrier(string name,List<ProxyAction> actions,InputManager.DeviceType mask,bool blocked){_actions=actions;this.blocked=blocked;}
        public void Dispose(){blocked=false;}
    }
}
namespace CS2RealWalkingG1Bridge
{
    internal enum RWTravelMode{Free,Navigation}
    internal static class RWWalkState{internal static RWTravelMode Mode;internal static void ForceFree(string reason){Mode=RWTravelMode.Free;}}
    internal static class RWTransitRide{internal static bool Active=false;}
    internal static class RWAutoEntry{internal static void Request(){}internal static void Cancel(){}}
}
