/*
MESSAGE FROM CREATOR: Este script foi adaptado para RL com ML-Agents, mas segue a estrutura do PrometeoCarController.
*/

using System.Collections;
using UnityEngine;
using Unity.MLAgents;
using Unity.MLAgents.Actuators;
using Unity.MLAgents.Sensors;

public class AgentCar : Agent
{
    //CAR SETUP
    [Space(20)]
    //[Header("CAR SETUP")]
    [Space(10)]
    [Range(20, 190)]
    public int maxSpeed = 90;
    [Range(10, 120)]
    public int maxReverseSpeed = 45;
    [Range(1, 10)]
    public int accelerationMultiplier = 2;
    [Space(10)]
    [Range(10, 45)]
    public int maxSteeringAngle = 27;
    [Range(0.1f, 1f)]
    public float steeringSpeed = 0.5f;
    [Space(10)]
    [Range(100, 600)]
    public int brakeForce = 350;
    [Range(1, 10)]
    public int decelerationMultiplier = 2;
    [Range(1, 10)]
    public int handbrakeDriftMultiplier = 5;
    [Space(10)]
    public Vector3 bodyMassCenter;

    //WHEELS
    public WheelCollider frontLeftCollider;
    public WheelCollider frontRightCollider;
    public WheelCollider rearLeftCollider;
    public WheelCollider rearRightCollider;

    //CAR DATA
    float carSpeed;
    float localVelocityZ;
    float localVelocityX;
    bool isTractionLocked;
    float steeringAxis;
    float throttleAxis;
    float driftingAxis;
    float FLWextremumSlip, FRWextremumSlip, RLWextremumSlip, RRWextremumSlip;
    WheelFrictionCurve FLwheelFriction, FRwheelFriction, RLwheelFriction, RRwheelFriction;
    DecisionRequester dr;
    EnvController envController;

    // VISUAL EFFECTS (igual Prometeo)
    [Header("VISUAL EFFECTS")]
    public ParticleSystem RLWParticle;
    public ParticleSystem RRWParticle;
    public TrailRenderer RLWTyreTrail;
    public TrailRenderer RRWTyreTrail;

    void Awake()
    {
        dr = GetComponent<DecisionRequester>();
    }

    void Start()
    {
        // Inicializa centro de massa
        if (GetComponent<Rigidbody>() != null)
            GetComponent<Rigidbody>().centerOfMass = bodyMassCenter;
        // Inicializa fricção das rodas igual Prometeo
        FLwheelFriction = new WheelFrictionCurve();
        FLwheelFriction.extremumSlip = frontLeftCollider.sidewaysFriction.extremumSlip;
        FLWextremumSlip = frontLeftCollider.sidewaysFriction.extremumSlip;
        FLwheelFriction.extremumValue = frontLeftCollider.sidewaysFriction.extremumValue;
        FLwheelFriction.asymptoteSlip = frontLeftCollider.sidewaysFriction.asymptoteSlip;
        FLwheelFriction.asymptoteValue = frontLeftCollider.sidewaysFriction.asymptoteValue;
        FLwheelFriction.stiffness = frontLeftCollider.sidewaysFriction.stiffness;
        FRwheelFriction = new WheelFrictionCurve();
        FRwheelFriction.extremumSlip = frontRightCollider.sidewaysFriction.extremumSlip;
        FRWextremumSlip = frontRightCollider.sidewaysFriction.extremumSlip;
        FRwheelFriction.extremumValue = frontRightCollider.sidewaysFriction.extremumValue;
        FRwheelFriction.asymptoteSlip = frontRightCollider.sidewaysFriction.asymptoteSlip;
        FRwheelFriction.asymptoteValue = frontRightCollider.sidewaysFriction.asymptoteValue;
        FRwheelFriction.stiffness = frontRightCollider.sidewaysFriction.stiffness;
        RLwheelFriction = new WheelFrictionCurve();
        RLwheelFriction.extremumSlip = rearLeftCollider.sidewaysFriction.extremumSlip;
        RLWextremumSlip = rearLeftCollider.sidewaysFriction.extremumSlip;
        RLwheelFriction.extremumValue = rearLeftCollider.sidewaysFriction.extremumValue;
        RLwheelFriction.asymptoteSlip = rearLeftCollider.sidewaysFriction.asymptoteSlip;
        RLwheelFriction.asymptoteValue = rearLeftCollider.sidewaysFriction.asymptoteValue;
        RLwheelFriction.stiffness = rearLeftCollider.sidewaysFriction.stiffness;
        RRwheelFriction = new WheelFrictionCurve();
        RRwheelFriction.extremumSlip = rearRightCollider.sidewaysFriction.extremumSlip;
        RRWextremumSlip = rearRightCollider.sidewaysFriction.extremumSlip;
        RRwheelFriction.extremumValue = rearRightCollider.sidewaysFriction.extremumValue;
        RRwheelFriction.asymptoteSlip = rearRightCollider.sidewaysFriction.asymptoteSlip;
        RRwheelFriction.asymptoteValue = rearRightCollider.sidewaysFriction.asymptoteValue;
        RRwheelFriction.stiffness = rearRightCollider.sidewaysFriction.stiffness;
        envController = FindObjectOfType<EnvController>();
    }

    void Update()
    {
        if (dr == null || !dr.enabled)
        {
            RequestDecision();
        }
    }

    //ENGINE AND BRAKING METHODS
    void GoForward()
    {
        carSpeed = (2 * Mathf.PI * frontLeftCollider.radius * frontLeftCollider.rpm * 60) / 1000f;
        localVelocityX = transform.InverseTransformDirection(GetComponent<Rigidbody>().velocity).x;
        localVelocityZ = transform.InverseTransformDirection(GetComponent<Rigidbody>().velocity).z;
        throttleAxis += Time.deltaTime * 3f;
        if (throttleAxis > 1f) throttleAxis = 1f;
        if (localVelocityZ < -1f)
        {
            Brakes();
        }
        else
        {
            if (Mathf.RoundToInt(carSpeed) < maxSpeed)
            {
                frontLeftCollider.brakeTorque = 0;
                frontLeftCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
                frontRightCollider.brakeTorque = 0;
                frontRightCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
                rearLeftCollider.brakeTorque = 0;
                rearLeftCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
                rearRightCollider.brakeTorque = 0;
                rearRightCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
            }
            else
            {
                frontLeftCollider.motorTorque = 0;
                frontRightCollider.motorTorque = 0;
                rearLeftCollider.motorTorque = 0;
                rearRightCollider.motorTorque = 0;
            }
        }
    }

    void GoReverse()
    {
        carSpeed = (2 * Mathf.PI * frontLeftCollider.radius * frontLeftCollider.rpm * 60) / 1000f;
        localVelocityX = transform.InverseTransformDirection(GetComponent<Rigidbody>().velocity).x;
        localVelocityZ = transform.InverseTransformDirection(GetComponent<Rigidbody>().velocity).z;
        throttleAxis -= Time.deltaTime * 3f;
        if (throttleAxis < -1f) throttleAxis = -1f;
        if (localVelocityZ > 1f)
        {
            Brakes();
        }
        else
        {
            if (Mathf.Abs(Mathf.RoundToInt(carSpeed)) < maxReverseSpeed)
            {
                frontLeftCollider.brakeTorque = 0;
                frontLeftCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
                frontRightCollider.brakeTorque = 0;
                frontRightCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
                rearLeftCollider.brakeTorque = 0;
                rearLeftCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
                rearRightCollider.brakeTorque = 0;
                rearRightCollider.motorTorque = (accelerationMultiplier * 50f) * throttleAxis;
            }
            else
            {
                frontLeftCollider.motorTorque = 0;
                frontRightCollider.motorTorque = 0;
                rearLeftCollider.motorTorque = 0;
                rearRightCollider.motorTorque = 0;
            }
        }
    }

    void ThrottleOff()
    {
        frontLeftCollider.motorTorque = 0;
        frontRightCollider.motorTorque = 0;
        rearLeftCollider.motorTorque = 0;
        rearRightCollider.motorTorque = 0;
    }

    void Brakes()
    {
        frontLeftCollider.brakeTorque = brakeForce;
        frontRightCollider.brakeTorque = brakeForce;
        rearLeftCollider.brakeTorque = brakeForce;
        rearRightCollider.brakeTorque = brakeForce;
    }

    void ApplyInput(float inputZ, float inputX, bool handbrake)
    {
        // --- Aceleração igual Prometeo ---
        if (inputZ > 0.05f)
        {
            GoForward();
        }
        else if (inputZ < -0.05f)
        {
            GoReverse();
        }
        else
        {
            ThrottleOff();
            throttleAxis = 0f;
        }
        // --- Direção (igual Prometeo) ---
        if (inputX > 0.05f)
        {
            TurnRight();
        }
        else if (inputX < -0.05f)
        {
            TurnLeft();
        }
        else if (Mathf.Abs(steeringAxis) > 0.01f)
        {
            ResetSteeringAngle();
        }
        // Handbrake
        if (handbrake)
        {
            Handbrake();
        }
        else
        {
            RecoverTraction();
        }
    }

    void TurnLeft()
    {
        steeringAxis -= (Time.deltaTime * 10f * steeringSpeed);
        if (steeringAxis < -1f) steeringAxis = -1f;
        float steeringAngle = steeringAxis * maxSteeringAngle;
        frontLeftCollider.steerAngle = Mathf.Lerp(frontLeftCollider.steerAngle, steeringAngle, steeringSpeed);
        frontRightCollider.steerAngle = Mathf.Lerp(frontRightCollider.steerAngle, steeringAngle, steeringSpeed);
    }

    void TurnRight()
    {
        steeringAxis += (Time.deltaTime * 10f * steeringSpeed);
        if (steeringAxis > 1f) steeringAxis = 1f;
        float steeringAngle = steeringAxis * maxSteeringAngle;
        frontLeftCollider.steerAngle = Mathf.Lerp(frontLeftCollider.steerAngle, steeringAngle, steeringSpeed);
        frontRightCollider.steerAngle = Mathf.Lerp(frontRightCollider.steerAngle, steeringAngle, steeringSpeed);
    }

    void ResetSteeringAngle()
    {
        if (steeringAxis < 0f)
            steeringAxis += (Time.deltaTime * 10f * steeringSpeed);
        else if (steeringAxis > 0f)
            steeringAxis -= (Time.deltaTime * 10f * steeringSpeed);
        if (Mathf.Abs(frontLeftCollider.steerAngle) < 1f)
            steeringAxis = 0f;
        float steeringAngle = steeringAxis * maxSteeringAngle;
        frontLeftCollider.steerAngle = Mathf.Lerp(frontLeftCollider.steerAngle, steeringAngle, steeringSpeed);
        frontRightCollider.steerAngle = Mathf.Lerp(frontRightCollider.steerAngle, steeringAngle, steeringSpeed);
    }

    void Handbrake()
    {
        driftingAxis += Time.deltaTime;
        float secureStartingPoint = driftingAxis * FLWextremumSlip * handbrakeDriftMultiplier;
        if (secureStartingPoint < FLWextremumSlip)
            driftingAxis = FLWextremumSlip / (FLWextremumSlip * handbrakeDriftMultiplier);
        if (driftingAxis > 1f) driftingAxis = 1f;
        isTractionLocked = true;
        if (driftingAxis < 1f)
        {
            FLwheelFriction.extremumSlip = FLWextremumSlip * handbrakeDriftMultiplier * driftingAxis;
            frontLeftCollider.sidewaysFriction = FLwheelFriction;
            FRwheelFriction.extremumSlip = FRWextremumSlip * handbrakeDriftMultiplier * driftingAxis;
            frontRightCollider.sidewaysFriction = FRwheelFriction;
            RLwheelFriction.extremumSlip = RLWextremumSlip * handbrakeDriftMultiplier * driftingAxis;
            rearLeftCollider.sidewaysFriction = RLwheelFriction;
            RRwheelFriction.extremumSlip = RRWextremumSlip * handbrakeDriftMultiplier * driftingAxis;
            rearRightCollider.sidewaysFriction = RRwheelFriction;
        }
        // --- EFEITOS VISUAIS DE DRIFT ---
        if (RLWParticle != null && !RLWParticle.isPlaying) RLWParticle.Play();
        if (RRWParticle != null && !RRWParticle.isPlaying) RRWParticle.Play();
        if (RLWTyreTrail != null) RLWTyreTrail.emitting = true;
        if (RRWTyreTrail != null) RRWTyreTrail.emitting = true;
    }

    void RecoverTraction()
    {
        isTractionLocked = false;
        driftingAxis -= (Time.deltaTime / 1.5f);
        if (driftingAxis < 0f) driftingAxis = 0f;
        if (FLwheelFriction.extremumSlip > FLWextremumSlip)
        {
            FLwheelFriction.extremumSlip = FLWextremumSlip * 5f * driftingAxis;
            frontLeftCollider.sidewaysFriction = FLwheelFriction;
            FRwheelFriction.extremumSlip = FRWextremumSlip * 5f * driftingAxis;
            frontRightCollider.sidewaysFriction = FRwheelFriction;
            RLwheelFriction.extremumSlip = RLWextremumSlip * 5f * driftingAxis;
            rearLeftCollider.sidewaysFriction = RLwheelFriction;
            RRwheelFriction.extremumSlip = RRWextremumSlip * 5f * driftingAxis;
            rearRightCollider.sidewaysFriction = RRwheelFriction;
        }
        else if (FLwheelFriction.extremumSlip < FLWextremumSlip)
        {
            FLwheelFriction.extremumSlip = FLWextremumSlip;
            frontLeftCollider.sidewaysFriction = FLwheelFriction;
            FRwheelFriction.extremumSlip = FRWextremumSlip;
            frontRightCollider.sidewaysFriction = FRwheelFriction;
            RLwheelFriction.extremumSlip = RLWextremumSlip;
            rearLeftCollider.sidewaysFriction = RLwheelFriction;
            RRwheelFriction.extremumSlip = RRWextremumSlip;
            rearRightCollider.sidewaysFriction = RRwheelFriction;
            driftingAxis = 0f;
        }
        // --- DESATIVA EFEITOS VISUAIS DE DRIFT ---
        if (RLWParticle != null && RLWParticle.isPlaying) RLWParticle.Stop();
        if (RRWParticle != null && RRWParticle.isPlaying) RRWParticle.Stop();
        if (RLWTyreTrail != null) RLWTyreTrail.emitting = false;
        if (RRWTyreTrail != null) RRWTyreTrail.emitting = false;
    }

    public override void CollectObservations(VectorSensor sensor)
    {
        sensor.AddObservation(transform.position.z);
        sensor.AddObservation(rearLeftCollider.rpm);
        sensor.AddObservation(rearRightCollider.rpm);
    }

    public override void OnActionReceived(ActionBuffers actions)
    {
        int aForwardBack = actions.DiscreteActions[0];
        int aSteer = actions.DiscreteActions[1];
        int aHandbrake = actions.DiscreteActions[2];
        float inputZ = 0f;
        float inputX = 0f;
        bool handbrake = false;
        if (aForwardBack == 1) inputZ = 1f;
        else if (aForwardBack == 2) inputZ = -1f;
        if (aSteer == 1) inputX = 1f;
        else if (aSteer == 2) inputX = -1f;
        if (aHandbrake == 1) handbrake = true;
        ApplyInput(inputZ, inputX, handbrake);
    }

    public override void Heuristic(in ActionBuffers actionsOut)
    {
        var d = actionsOut.DiscreteActions;
        d[0] = 0;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) d[0] = 1;
        else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) d[0] = 2;
        d[1] = 0;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) d[1] = 1;
        else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) d[1] = 2;
        d[2] = 0;
        if (Input.GetKey(KeyCode.Space)) d[2] = 1;
    }

    void OnCollisionEnter(Collision collision)
    {
        if (collision.gameObject.CompareTag("Checkpoint"))
        {
            if (envController != null)
            {
                Debug.Log("Agente encostou no checkpoint!");
                envController.TriggerReset(1f, "checkpoint");
            }
        }
        else if (collision.gameObject.CompareTag("Wall"))
        {
            if (envController != null)
            {
                Debug.Log("Agente encostou na parede!");
                envController.TriggerReset(-1f, "Wall");
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Checkpoint"))
        {
            if (envController != null)
            {
                Debug.Log("Agente atravessou o checkpoint (trigger)!");
                envController.TriggerReset(1f, "checkpoint");
            }
        }
        else if (other.CompareTag("Wall"))
        {
            if (envController != null)
            {
                Debug.Log("Agente atravessou a parede (trigger)!");
                envController.TriggerReset(-1f, "Wall");
            }
        }
    }
}