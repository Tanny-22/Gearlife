using UnityEngine;
namespace DivingInBangkok {
public sealed class DriverRigAnchors:MonoBehaviour {
public Transform driverSeatAnchor,driverEntryAnchor,driverExitAnchor;
public Transform steeringWheel,steeringGripLeft,steeringGripRight,acceleratorTarget,brakeTarget,gearSelectorTarget,handbrakeTarget,leftFootRest;
public Camera driverCamera;
public VehicleDoorController doors;
public bool hasPhysicalBrake,hasPhysicalSelector,hasPhysicalHandbrake;
public float steeringRange=136,hipHeight=.8347f,wristToGrip=.13f;
public Vector3 steeringAxisLocal;
public Vector3 steeringCenterLocal;
}
}