//______________________________________________

// ALIyerEdon

// https://assetstore.unity.com/publishers/23606

//______________________________________________



using System.Collections;

using UnityEngine;

using ALIyerEdon;



namespace ALIyerEdon

{

    public class SmoothFollow2 : MonoBehaviour

    {

        public Transform target;



        public float smooth = 0.33f;

        public float distance = 4.56f;

        public float height = 0.5f;

        public float Angle = 6.39f;

        [HideInInspector] public float daynamicCameraIntensity = 0.5f;



        public LayerMask lineOfSightMask = 0;



        Rigidbody myRigidbody;

        float yVelocity;

        float xVelocity;



        IEnumerator Start()

        {

            GameObject player = null;

            float timeout = 15f;

            while (!player && timeout > 0f)

            {

                player = RCC_PlayerBridge.FindLocalPlayerObject();

                if (!player)

                {

                    timeout -= Time.unscaledDeltaTime;

                    yield return null;

                }

            }



            if (!player)

                yield break;



            yield return new WaitForEndOfFrame();

            BindToPlayer(player);

        }



        void BindToPlayer(GameObject player)

        {

            if (!player)

                return;



            target = player.transform;

            myRigidbody = target.GetComponent<Rigidbody>();

            if (!myRigidbody)

                myRigidbody = target.GetComponentInChildren<Rigidbody>();



            transform.position = new Vector3(target.position.x, target.position.y + 300f, target.position.z);



            Transform lookTarget = GetCameraLookTarget(player);

            if (lookTarget)

                transform.LookAt(lookTarget);

        }



        Transform GetCameraLookTarget(GameObject player)

        {

            RCC_PlayerBridge rccPlayer = player.GetComponent<RCC_PlayerBridge>();

            if (rccPlayer)

                return rccPlayer.GetCameraLookTarget();



            Car_AI carAI = player.GetComponent<Car_AI>();

            if (carAI && carAI.rayPosition)

                return carAI.rayPosition;



            return player.transform;

        }



        bool TryRebindTarget()

        {

            if (target != null)

                return true;



            GameObject player = RCC_PlayerBridge.FindLocalPlayerObject();

            if (!player)

                return false;



            BindToPlayer(player);

            return target != null;

        }



        void Update()

        {

            if (!TryRebindTarget())

                return;



            float xAngle = Mathf.SmoothDampAngle(transform.eulerAngles.x,

                target.eulerAngles.x + Angle, ref xVelocity, smooth);



            float yAngle = Mathf.SmoothDampAngle(transform.eulerAngles.y,

                target.eulerAngles.y, ref yVelocity, smooth);



            transform.eulerAngles = new Vector3(xAngle, yAngle, 0.0f);



            var direction = transform.rotation * -Vector3.forward;

            var targetDistance = AdjustLineOfSight(target.position + new Vector3(0, height, 0), direction);



            transform.position = target.position + new Vector3(0, height, 0) +

                direction * (targetDistance + daynamicCameraIntensity);

        }



        float AdjustLineOfSight(Vector3 lookTarget, Vector3 direction)

        {

            if (Physics.Raycast(lookTarget, direction, out RaycastHit hit, distance, lineOfSightMask.value))

                return hit.distance;



            return distance;

        }

    }

}


