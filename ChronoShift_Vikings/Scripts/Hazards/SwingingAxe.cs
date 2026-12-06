using UnityEngine;

namespace ChronoShift.Vikings
{
    // Lab 5 Hinge Joint: the axe hangs from the beam with a HingeJoint2D that uses Limits and a Motor.
    // When the axe reaches a limit, the motor speed is reversed, so it swings back and forth.
    public class SwingingAxe : MonoBehaviour
    {
        public HingeJoint2D hinge;

        JointLimitState2D lastState;

        void Start()
        {
            if (hinge == null) hinge = GetComponent<HingeJoint2D>();
            lastState = hinge.limitState;
        }

        void FixedUpdate()
        {
            JointLimitState2D state = hinge.limitState;
            bool atLimit = state == JointLimitState2D.UpperLimit || state == JointLimitState2D.LowerLimit;
            if (atLimit && state != lastState)
            {
                JointMotor2D motor = hinge.motor;
                motor.motorSpeed = -motor.motorSpeed;
                hinge.motor = motor;
            }
            lastState = state;
        }
    }
}
