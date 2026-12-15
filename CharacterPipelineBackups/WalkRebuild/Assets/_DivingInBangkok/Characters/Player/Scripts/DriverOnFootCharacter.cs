using UnityEngine;
using UnityEngine.InputSystem;
namespace DivingInBangkok {
[DefaultExecutionOrder(-50), RequireComponent(typeof(CharacterController))]
public sealed class DriverOnFootCharacter : MonoBehaviour {
    public TaxiPowertrain taxi;
    public TaxiInput input;
    public Transform standingView;
    public CharacterVisual visual;
    public float moveSpeed=.70f;
    public VehicleDriverAnimation driverAnimation;
    public void ResetVertical(){vertical=0;}
    CharacterController capsule;
    Vector3 originalViewPosition; Quaternion originalViewRotation;
    bool wasSeated=true; float vertical;
    public bool IsOnFoot => taxi && !taxi.IsSeated;
    void Awake() {
        capsule=GetComponent<CharacterController>();
        if(standingView) {originalViewPosition=standingView.localPosition;originalViewRotation=standingView.localRotation;}
        transform.SetParent(null,true);
        if(!driverAnimation)SetVisible(false);
    }
    void SetVisible(bool show) {
        capsule.enabled=show;
        if(visual && visual.visualRoot) visual.visualRoot.gameObject.SetActive(show);
    }
    void Update() {
        if(!taxi || !input || !standingView) return;
        if(driverAnimation && driverAnimation.enabled){
            if(driverAnimation.ControlsWalking){
                if(Time.timeScale>0 && input.isActiveAndEnabled && !input.ServiceControlsLocked)Move(new Vector2(Pressed("Steer Right")-Pressed("Steer Left"),Pressed("Throttle")-Pressed("Brake")),Time.deltaTime);
                standingView.position=transform.position+Vector3.up*1.45f-standingView.forward*2.8f;
            } else if(taxi.IsSeated){standingView.localPosition=originalViewPosition;standingView.localRotation=originalViewRotation;}
            return;
        }
        bool seated=taxi.IsSeated;
        if(seated!=wasSeated) {
            if(!seated) {
                capsule.enabled=false;
                var exit=standingView.position;
                if(Physics.Raycast(exit+Vector3.up*2,Vector3.down,out var hit,20,~0,QueryTriggerInteraction.Ignore)) exit=hit.point;
                transform.position=exit;
                transform.rotation=Quaternion.Euler(0,standingView.eulerAngles.y,0);vertical=0;
                SetVisible(true);
            } else {
                SetVisible(false);
                standingView.localPosition=originalViewPosition;standingView.localRotation=originalViewRotation;
            }
            wasSeated=seated;
        }
        if(!seated) {
            if(Time.timeScale>0 && input.isActiveAndEnabled && !input.ServiceControlsLocked) {
                float x=Pressed("Steer Right")-Pressed("Steer Left");
                float z=Pressed("Throttle")-Pressed("Brake");
                Move(new Vector2(x,z),Time.deltaTime);
            }
            standingView.position=transform.position+Vector3.up*1.45f-standingView.forward*2.8f;
        }
    }
    float Pressed(string name) => input.FindSettingAction(name)?.IsPressed()==true ? 1 : 0;
    public void Move(Vector2 axes,float seconds) {
        if(!capsule || !capsule.enabled || seconds<=0) return;
        Vector3 forward=Vector3.ProjectOnPlane(standingView ? standingView.forward:transform.forward,Vector3.up).normalized;
        Vector3 direction=forward*axes.y+Vector3.Cross(Vector3.up,forward)*axes.x;
        direction=Vector3.ClampMagnitude(direction,1);
        vertical=capsule.isGrounded ? -2 : vertical+Physics.gravity.y*seconds;
        capsule.Move((direction*moveSpeed+Vector3.up*vertical)*seconds);
    }
    void OnDisable() {
        if(standingView) {standingView.localPosition=originalViewPosition;standingView.localRotation=originalViewRotation;}
    }
}
}