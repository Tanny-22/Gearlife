using System;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class TutorialManager : MonoBehaviour
    {
        public enum Check
        {
            Engine, Brake, Drive, ReleaseParkingBrake, Accelerate, Steer, Stop, LeftSignal, RightSignal,
            LeftMirror, RightMirror, FreeLook, ForwardLock, GpsBay, RedStop, YieldCrossing, GreenCrossed,
            LegalParking, TaxiPickup, TaxiDropoff, OpenPhone, SelectDelivery, AcceptOrder, CollectOrder, DeliverOrder,
            ControlledStop, SignalMirrorTurn, ParallelPark, ForwardLane, ReverseLane, ReversePark, TrafficExitSignal
        }

        [Serializable] private sealed class Step
        {
            public Check check;
            [TextArea] public string instruction;
            public string[] actions;
            [TextArea] public string examinerLine;
        }

        [Serializable] private sealed class Lesson
        {
            public string title;
            public Transform checkpoint;
            public Step[] steps;
        }

        [SerializeField] private Lesson[] lessons, examStations;
        [SerializeField] private ExaminationScore score;
        [SerializeField] private ExaminationUI examUi;
        [SerializeField] private BoxCollider controlStop, turnExit, parallelBay, laneForward, laneReturn, reverseBay;
        [SerializeField] private Transform stopLine;
        [SerializeField] private GameObject[] stationMarkers;
        [SerializeField, Range(2, 30)] private float parkingAngle = 12f;
        private enum Mode { Registration, Practice, Ready, Exam, Result, Extras }
        private Mode mode;
        private bool IsExam => mode == Mode.Exam;
        private bool IsDrivingCourse => mode is Mode.Practice or Mode.Exam;
        private Lesson[] Course => IsDrivingCourse ? examStations : lessons;
        private readonly System.Collections.Generic.HashSet<UnityEngine.Object> contacts = new();
        private bool contactInvalid, pastStopLine, signalledAndChecked, turnReported, parkingReported, backedIntoBay;
        [SerializeField] private TaxiPowertrain taxi;
        [SerializeField] private TaxiInput input;
        [SerializeField] private TaxiCameraController cameraView;
        [SerializeField] private BoxCollider chassis, approach, farSide;
        [SerializeField] private GpsNavigator gps;
        [SerializeField] private Transform parkingDestination;
        [SerializeField] private CurbSegment parkingBay;
        [SerializeField] private IntersectionController intersection;
        [SerializeField] private CrosswalkController crosswalk;
        [SerializeField] private GameObject trainingPedestrian;
        [SerializeField] private MissionManager missions;
        [SerializeField] private DriverInfoMenuController phone;
        [SerializeField, Tooltip("มือถือใหม่ 2D (เว้นว่าง = หาเอง)")] private PhoneManager phone2D;
        private bool phoneSeen;
        [SerializeField] private DriverJobManager jobs;
        [SerializeField] private DeliveryOrderManager delivery;
        [SerializeField] private TutorialUIController ui;
        [SerializeField] private string mainMenuScene;

        private Rigidbody body;
        private int lesson, step;
        private bool brakeHeld, greenObserved, ended;
        private int deliveriesAtEntry;

        public int LessonNumber => lesson + 1;
        public int StepNumber => step + 1;
        public bool Finished => ended;

        private void Start()
        {
            body = taxi.GetComponent<Rigidbody>();
            ended = true;
            ui.Complete("");
            SetMenuControls(true);
            SetStationMarkers();
            examUi.Registration();
        }

        private void Update()
        {
            if (!phone2D) phone2D = PhoneManager.Instance;
            if (phone2D && phone2D.IsOpen) phoneSeen = true;
            if (Time.timeScale > 0f) Evaluate();
        }

        private void ClosePhones()
        {
            phoneSeen = false;
            if (phone && phone.isActiveAndEnabled) phone.Close();
            if (!phone2D) phone2D = PhoneManager.Instance;
            if (phone2D) phone2D.Close();
        }

        public void Evaluate()
        {
            if (ended || !body) return;
            if (IsDrivingCourse && lesson == 6) ObserveTraffic();
            if (ended) return;
            var current = Course[lesson].steps[step];
            if (!Met(current.check)) return;
            if (++step < Course[lesson].steps.Length)
            {
                Present();
                return;
            }

            if (IsExam) score.CompleteStation();
            if (lesson == Course.Length - 1)
            {
                if (IsExam) FinishExam();
                else ShowReady();
            }
            else { lesson++; EnterLesson(); }
        }

        public void RestartLesson()
        {
            if (ended || Time.timeScale <= 0f) return;
            EnterLesson();
        }

        public void SkipTutorial()
        {
            if (!ended && !IsExam && Time.timeScale > 0f) ShowReady();
        }

        public void ReturnToMainMenu()
        {
            if (Time.timeScale > 0f) SceneTransition.Load(mainMenuScene);
        }

        private void EnterLesson()
        {
            step = 0;
            brakeHeld = greenObserved = false;
            contactInvalid = pastStopLine = signalledAndChecked = turnReported = parkingReported = backedIntoBay = false;
            contacts.Clear();
            ClosePhones();
            if (delivery.isActiveAndEnabled) delivery.ResetPractice();
            if (jobs.isActiveAndEnabled) jobs.ResetPractice();
            jobs.gameObject.SetActive(mode == Mode.Extras && lesson == 7);
            trainingPedestrian.SetActive(IsDrivingCourse && lesson == 6);

            var point = Course[lesson].checkpoint;
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            body.position = point.position;
            body.rotation = point.rotation;
            taxi.transform.SetPositionAndRotation(point.position, point.rotation);
            Physics.SyncTransforms();
            taxi.SetControls(0, 0, 0);
            if (!taxi.IsSeated) taxi.ToggleSeat();
            ClearTurnSignal();
            ((AutomaticTaxiTransmission)taxi.Transmission).TrySelect(AutomaticTaxiTransmission.Position.Park, 0);
            if (!taxi.ParkingBrake) taxi.ToggleParkingBrake();
            if (lesson == 0 && taxi.EngineRunning) taxi.ToggleIgnition();

            gps.SetDestination(null);
            if (IsDrivingCourse && lesson == 7) gps.SetDestination(parkingDestination, "EXAM FINISH");
            if (mode == Mode.Extras && lesson == 6) missions.BeginPracticeTrip();
            if (mode == Mode.Extras && lesson == 7)
            {
                missions.ResetPracticeTrip();
                deliveriesAtEntry = delivery.CompletedCount;
            }
            gps.RefreshRoute();
            SetStationMarkers();
            Present();
        }

        private bool Met(Check check)
        {
            float speed = taxi.SpeedMetersPerSecond;
            bool stopped = speed < .20f;
            bool secured = stopped && (taxi.ParkingBrake || taxi.Transmission.LocksWheels);
            switch (check)
            {
                case Check.Engine: return taxi.EngineRunning;
                case Check.Brake: return taxi.BrakeDemand > .35f;
                case Check.Drive: return taxi.Transmission.DriveDirection == 1;
                case Check.ReleaseParkingBrake: return !taxi.ParkingBrake;
                case Check.Accelerate: return speed >= 4f;
                case Check.Steer: return speed >= 2f && Mathf.Abs(taxi.SteeringDegrees) >= 3f;
                case Check.Stop:
                    brakeHeld |= taxi.BrakeDemand > .35f;
                    return brakeHeld && stopped;
                case Check.LeftSignal: return taxi.TurnSignal == TaxiPowertrain.Signal.Left;
                case Check.RightSignal: return taxi.TurnSignal == TaxiPowertrain.Signal.Right;
                case Check.LeftMirror: return cameraView.IsForwardLocked && input.MirrorLook < -.5f;
                case Check.RightMirror: return cameraView.IsForwardLocked && input.MirrorLook > .5f;
                case Check.FreeLook: return !cameraView.IsForwardLocked && Mathf.Abs(cameraView.LookYaw) > 2f;
                case Check.ForwardLock: return cameraView.IsForwardLocked;
                case Check.GpsBay: return gps.Destination == parkingDestination && secured && InsideParking();
                case Check.RedStop: return stopped && taxi.BrakeDemand > .35f && Inside(approach) && intersection.IsRed(IntersectionController.Axis.NorthSouth);
                case Check.YieldCrossing: return stopped && Inside(approach) && crosswalk.Occupied;
                case Check.GreenCrossed:
                    if (Inside(approach)) greenObserved = intersection.CanEnter(IntersectionController.Axis.NorthSouth) && !crosswalk.Occupied;
                    return greenObserved && !crosswalk.Occupied && (IsDrivingCourse && lesson == 6
                        ? Inside(turnExit) && taxi.TurnSignal == TaxiPowertrain.Signal.Left &&
                          Vector3.Dot(taxi.transform.forward, turnExit.transform.forward) >= .86f
                        : Inside(farSide));
                case Check.ControlledStop: return stopped && taxi.BrakeDemand > .35f && Inside(controlStop) && !contactInvalid;
                case Check.SignalMirrorTurn: return VerifyTurn();
                case Check.ParallelPark: return ParkCorrectly(parallelBay, secured);
                case Check.ForwardLane: return !contactInvalid && Inside(laneForward) && taxi.Transmission.DriveDirection == 1 &&
                    Vector3.Dot(body.linearVelocity, laneForward.transform.forward) > .25f;
                case Check.ReverseLane: return !contactInvalid && Inside(laneReturn) && Backing() &&
                    Vector3.Dot(taxi.transform.forward, laneReturn.transform.forward) > .9f;
                case Check.ReversePark:
                    backedIntoBay |= Inside(reverseBay) && Backing();
                    return backedIntoBay && ParkCorrectly(reverseBay, secured);
                case Check.TrafficExitSignal: return taxi.TurnSignal == TaxiPowertrain.Signal.Left && stopped && Inside(approach);
                case Check.LegalParking: return secured && InsideParking();
                case Check.TaxiPickup: return missions.CurrentStage == MissionManager.Stage.ToDropoff;
                case Check.TaxiDropoff: return missions.CurrentStage == MissionManager.Stage.Result && missions.CanLeaveTaxiJob;
                case Check.OpenPhone: return phoneSeen || (phone && phone.isActiveAndEnabled && phone.IsOpen);
                case Check.SelectDelivery: return jobs.ActiveJob == DriverJobManager.Job.FoodDelivery;
                case Check.AcceptOrder: return delivery.Busy;
                case Check.CollectOrder: return delivery.CurrentState == DeliveryOrderManager.State.ToDropoff;
                case Check.DeliverOrder: return delivery.CompletedCount > deliveriesAtEntry;
                default: return false;
            }
        }

        private bool InsideParking()
        {
            if (!parkingBay.AllowsParking(720, false)) return false;
            return Inside(parkingBay.GetComponent<BoxCollider>());
        }

        private bool Inside(BoxCollider zone)
        {
            Vector3 half = chassis.size * .5f;
            Vector3 size = zone.size * .5f;
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
            {
                Vector3 point = chassis.transform.TransformPoint(chassis.center + new Vector3(x * half.x, 0, z * half.z));
                Vector3 delta = zone.transform.InverseTransformPoint(point) - zone.center;
                if (Mathf.Abs(delta.x) > size.x || Mathf.Abs(delta.y) > size.y || Mathf.Abs(delta.z) > size.z) return false;
            }

            return true;
        }

        private void Present()
        {
            var current = Course[lesson];
            ui.Show($"{lesson + 1:00} / {Course.Length:00}  {current.title}",
                current.steps[step].instruction, $"{step + 1} / {current.steps.Length}",
                current.steps[step].actions, input);
            ui.SetControlButtons(true, !IsExam);
            examUi.Station(current.steps[step].examinerLine, IsExam
                ? $"PRACTICAL EXAM  ·  Attempt {score.Attempts}  ·  Mistakes {score.Mistakes}"
                : IsDrivingCourse ? "GUIDED PRACTICE" : "SUPPLEMENTAL PRACTICE");
        }

        public void BeginPractice() => StartCourse(Mode.Practice, 0);
        public void BeginExamination()
        {
            if (mode != Mode.Ready && (mode != Mode.Result || !score.RetryAllowed)) return;
            score.Begin();
            StartCourse(Mode.Exam, 0);
        }

        public void BeginSupplementalPractice() => StartCourse(Mode.Extras, 6);

        private void StartCourse(Mode startMode, int startLesson)
        {
            if (!body || Time.timeScale <= 0f) return;
            SetMenuControls(false);
            mode = startMode;
            ended = false;
            lesson = startLesson;
            EnterLesson();
        }

        public void RecordContact(Collider other, float impactSpeed)
        {
            if (!IsDrivingCourse || !other || ended) return;
            var obstacle = other.GetComponentInParent<ExaminationObstacle>();
            var pedestrian = other.GetComponentInParent<PedestrianWalker>();
            if (!obstacle && !pedestrian && impactSpeed < .9f) return;
            UnityEngine.Object contact = obstacle ? obstacle : pedestrian ? (UnityEngine.Object)pedestrian : other;
            if (!contacts.Add(contact)) return;
            contactInvalid |= obstacle || pedestrian;
            RecordFault(obstacle && obstacle.ParkingBoundary ? ExaminationScore.Fault.Parking : ExaminationScore.Fault.Collision,
                pedestrian ? "Contact with a pedestrian." : obstacle ? "Contact with a course marker. Restart the station." : "Vehicle collision.",
                pedestrian: pedestrian);
        }

        private void ObserveTraffic()
        {
            float nose = float.NegativeInfinity;
            var half = chassis.size * .5f;
            for (int x = -1; x <= 1; x += 2)
                for (int z = -1; z <= 1; z += 2)
                    nose = Mathf.Max(nose, Vector3.Dot(chassis.transform.TransformPoint(chassis.center +
                        new Vector3(x * half.x, 0f, z * half.z)) - stopLine.position, stopLine.forward));
            bool nowPast = nose > 0f;
            if (nowPast && !pastStopLine)
            {
                bool red = intersection.IsRed(IntersectionController.Axis.NorthSouth);
                if (red || crosswalk.Occupied)
                    RecordFault(ExaminationScore.Fault.Traffic, red ? "Crossed the stop line on red." :
                        "Entered the occupied crosswalk.", redLight: red);
            }
            pastStopLine = nowPast;
        }

        private bool VerifyTurn()
        {
            if (Inside(approach))
            {
                if (taxi.TurnSignal == TaxiPowertrain.Signal.Left && cameraView.IsForwardLocked && input.MirrorLook < -.5f)
                    signalledAndChecked = true;
            }
            if (!Inside(turnExit) || taxi.Transmission.DriveDirection != 1 ||
                Vector3.Dot(taxi.transform.forward, turnExit.transform.forward) < .86f || taxi.SpeedMetersPerSecond <= .2f)
                return false;
            if (signalledAndChecked && taxi.TurnSignal == TaxiPowertrain.Signal.Left && !contactInvalid) return true;
            if (!turnReported)
            {
                turnReported = true;
                RecordFault(ExaminationScore.Fault.Signal, "Check the left mirror and signal before turning. Restart the station.");
            }
            return false;
        }

        private bool ParkCorrectly(BoxCollider zone, bool secured)
        {
            if (!secured || !Inside(zone) || contactInvalid) return false;
            if (Vector3.Angle(taxi.transform.forward, zone.transform.forward) <= parkingAngle) return true;
            if (!parkingReported)
            {
                parkingReported = true;
                RecordFault(ExaminationScore.Fault.Parking, "Straighten the taxi within the bay.");
            }
            return false;
        }

        private bool Backing() => taxi.Transmission.DriveDirection == -1 &&
            Vector3.Dot(body.linearVelocity, taxi.transform.forward) < -.25f;

        private void RecordFault(ExaminationScore.Fault fault, string problem, bool redLight = false, bool pedestrian = false)
        {
            examUi.Warn(problem);
            if (!IsExam) return;
            score.Record(fault, Course[lesson].title, problem, redLight, pedestrian);
            if (score.Failed) FinishExam();
        }

        private void FinishExam()
        {
            FinishDriving();
            mode = Mode.Result;
            SetMenuControls(true);
            ui.Complete("");
            examUi.Result(score, examStations.Length);
        }

        private void ShowReady()
        {
            FinishDriving();
            mode = Mode.Ready;
            SetMenuControls(true);
            ui.Complete("");
            examUi.Ready();
        }

        private void ClearTurnSignal()
        {
            switch (taxi.TurnSignal)
            {
                case TaxiPowertrain.Signal.Left: taxi.ToggleLeftSignal(); break;
                case TaxiPowertrain.Signal.Right: taxi.ToggleRightSignal(); break;
                case TaxiPowertrain.Signal.Hazard: taxi.ToggleHazards(); break;
            }
        }

        private void SetStationMarkers()
        {
            for (int i = 0; i < stationMarkers.Length; i++)
                if (stationMarkers[i]) stationMarkers[i].SetActive(!ended && IsDrivingCourse && lesson == i);
        }

        private void SetMenuControls(bool open)
        {
            input.SetServiceControlsLocked(open);
            if (!open) return;

            cameraView.SetDriverInfoOpen(false);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            taxi.SetControls(0, 0, 1);
        }

        private void FinishDriving()
        {
            ended = true;
            SetStationMarkers();
            ClosePhones();
            if (delivery.isActiveAndEnabled) delivery.ResetPractice();
            jobs.gameObject.SetActive(false);
            trainingPedestrian.SetActive(false);
            missions.ResetPracticeTrip();
            gps.SetDestination(null);
        }
    }
}
