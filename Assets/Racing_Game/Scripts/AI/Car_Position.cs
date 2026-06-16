//______________________________________________
// ALIyerEdon
// https://assetstore.unity.com/publishers/23606
//______________________________________________

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using ALIyerEdon;

namespace ALIyerEdon
{
    public class Car_Position : MonoBehaviour
    {
        // Racer id
        public int RacerID = 0;
        [Space(7)]
        public string RacerName;

        [HideInInspector] public int currentPosition;

        // Current lpa, checkpoint and distance to the next checkpoint
        [HideInInspector] public int currentLap, currentCheckpoint;
        [HideInInspector] public float nextCheckpointDistance;
        [HideInInspector] public bool canPassLap = true;

        // Internal variables
        [HideInInspector] public string totalPoints;
        [HideInInspector] public Transform nextCheckpoint;
        Race_Manager race_Manager;
        Coroutine _distanceRoutine;
        bool _tracking = true;

        // Race position images
        [HideInInspector] public bool displayPosition = false;
        [Space(5)]
        public GameObject[] localPositions;

        // Update function interval
        [Space(5)]
        public float updateInterval = 0.1f;

        void Start()
        {
            race_Manager = GameObject.FindObjectOfType<Race_Manager>();
            Update_Position(currentPosition);
            BeginTracking();
        }

        public void BeginTracking()
        {
            _tracking = true;
            if (_distanceRoutine == null)
                _distanceRoutine = StartCoroutine(Check_Distance());
        }

        public void StopTracking()
        {
            _tracking = false;
            if (_distanceRoutine != null)
            {
                StopCoroutine(_distanceRoutine);
                _distanceRoutine = null;
            }
        }

        public static void StopAllTracking()
        {
            foreach (Car_Position cp in FindObjectsOfType<Car_Position>())
            {
                if (cp)
                    cp.StopTracking();
            }
        }

        void OnDisable()
        {
            StopTracking();
        }

        // Update is called once per frame
        void Update()
        {
            if (!nextCheckpoint)
                return;

            // Draw a ray to the next checkpoint with a white color
            Debug.DrawRay(transform.position, nextCheckpoint.position - transform.position, Color.white);
        }

        IEnumerator Check_Distance()
        {
            while (_tracking)
            {
                yield return new WaitForSeconds(updateInterval);

                if (!_tracking || !nextCheckpoint)
                    continue;

                if (!race_Manager)
                    race_Manager = GameObject.FindObjectOfType<Race_Manager>();

                if (!race_Manager)
                    continue;

                nextCheckpointDistance = Vector3.Distance(transform.position, nextCheckpoint.position);

                float progress = ComputeProgressScore();
                totalPoints = progress.ToString();
                race_Manager.Update_Position(RacerID, progress);
            }

            _distanceRoutine = null;
        }

        public float ComputeProgressScore()
        {
            return currentLap * 10000000f + currentCheckpoint * 100000f + (100000f - nextCheckpointDistance);
        }

        public void Update_Position(int position)
        {
            if (localPositions == null || localPositions.Length == 0)
                return;

            if (position < 0 || position >= localPositions.Length)
                return;

            for (int a = 0; a < localPositions.Length; a++)
            {
                if (localPositions[a])
                    localPositions[a].SetActive(false);
            }

            if (localPositions[position])
                localPositions[position].SetActive(displayPosition);

        }

        public void CanPass_Lap()
        {
            StartCoroutine(CanPassLap_Delay());
        }
        IEnumerator CanPassLap_Delay()
        {
            yield return new WaitForSeconds(20f);
            canPassLap = true;
        }
    }
}