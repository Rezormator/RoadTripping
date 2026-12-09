using UnityEngine;

[CreateAssetMenu(menuName = "RoadTripping/Car Config", fileName = "CarConfig")]
public class CarConfig : ScriptableObject
{
    [field: Header("Engine")]
    [field: SerializeField] public float MotorTorque { get; private set; } = 600f;
    [field: SerializeField, Range(0f, 1f)] public float LaunchRevs { get; private set; } = 0.35f;

    [field: Header("Engine Audio")]
    [field: SerializeField] public float IdlePitch { get; private set; } = 0.85f;
    [field: SerializeField] public float MaxRevPitch { get; private set; } = 1.7f;
    [field: SerializeField, Range(0f, 1f)] public float IdleVolume { get; private set; } = 0.23f;
    [field: SerializeField, Range(0f, 1f)] public float MaxRevVolume { get; private set; } = 0.8f;
    [field: SerializeField] public float RevResponse { get; private set; } = 4f;
    [field: SerializeField] public float EngineFadeTime { get; private set; } = 0.3f;
    [field: SerializeField] public float EngineCatchDelay { get; private set; } = 3.5f;
    [field: SerializeField] public float EngineCatchFadeTime { get; private set; } = 0.9f;

    [field: Header("Brakes")]
    [field: SerializeField] public float BrakeTorque { get; private set; } = 3000f;
    [field: SerializeField] public float EngineBrakeTorque { get; private set; } = 150f;
    [field: SerializeField] public float HandbrakeTorque { get; private set; } = 5000f;
    [field: SerializeField] public float HandbrakeLeverAngle { get; private set; } = 25f;
    [field: SerializeField] public float HandbrakeLeverSpeed { get; private set; } = 250f;
    [field: SerializeField] public float ParkingBrakeTorque { get; private set; } = 5000f;

    [field: Header("Ignition Key")]
    [field: SerializeField] public float KeyOnAngle { get; private set; } = 60f;
    [field: SerializeField] public float KeyStartAngle { get; private set; } = 90f;
    [field: SerializeField] public float KeyStartHold { get; private set; } = 1.6f;
    [field: SerializeField] public float KeySpeed { get; private set; } = 600f;

    [field: Header("Pushing")]
    [field: SerializeField] public float RollingDeceleration { get; private set; } = 0.5f;
    [field: SerializeField] public float PushSpeed { get; private set; } = 0.5f;

    [field: Header("Steering")]
    [field: SerializeField] public float MaxSteerAngle { get; private set; } = 30f;
    [field: SerializeField] public float HighSpeedSteerAngle { get; private set; } = 10f;
    [field: SerializeField] public float SteerSpeed { get; private set; } = 90f;
    [field: SerializeField] public float SteeringWheelRatio { get; private set; } = -6f;

    [field: Header("Speedometer")]
    [field: SerializeField] public float SpeedometerMaxKmh { get; private set; } = 150f;
    [field: SerializeField] public float SpeedometerModelKmh { get; private set; } = 70f;
    [field: SerializeField] public float SpeedometerDegreesPerKmh { get; private set; } = 1.8f;

    [field: Header("Fuel")]
    [field: SerializeField] public float FuelTankCapacity { get; private set; } = 45f;
    [field: SerializeField] public float StartFuel { get; private set; } = 45f;
    [field: SerializeField] public float FuelPer100Km { get; private set; } = 9f;
    [field: SerializeField] public float IdleFuelPerHour { get; private set; } = 0.8f;
    [field: SerializeField] public float FuelConsumptionScale { get; private set; } = 30f;
    [field: SerializeField] public float FuelPourRate { get; private set; } = 1f;
    [field: SerializeField, Range(0f, 1f)] public float FuelNeedleModelLevel { get; private set; } = 0.5f;
    [field: SerializeField] public float FuelNeedleSweep { get; private set; } = 90f;

    [field: Header("Lights")]
    [field: SerializeField, Range(0f, 1f)] public float BatteryLightFactor { get; private set; } = 0.35f;
    [field: SerializeField, Range(0f, 1f)] public float CourtesyLightIdleLevel { get; private set; } = 0.08f;
    [field: SerializeField] public float CourtesyLightHoldTime { get; private set; } = 2f;
    [field: SerializeField] public float CourtesyLightFadeTime { get; private set; } = 1.5f;

    [field: Header("Body")]
    [field: SerializeField] public Vector3 CenterOfMass { get; private set; } = new Vector3(0f, 0.45f, 0f);
}
