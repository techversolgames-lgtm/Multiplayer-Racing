//______________________________________________
// ALIyerEdon
// https://assetstore.unity.com/publishers/23606
//______________________________________________

using UnityEngine;
using System.Collections;
using ALIyerEdon;

namespace ALIyerEdon
{
	public class CameraSwitch : MonoBehaviour
	{

		// MainCamera
		GameObject mainCamera;

		[Header("The first slot must be empty")]
		[Header("Because is used for Main camera")]
		[Space(3)]

		[Header("Camera List :")]
		// List of the camera's gameObjects
		public GameObject[] cameras;

		// Hold curent active camera id
		int currentCamera = 0;

		void Start()
		{
			mainCamera = GameObject.Find("Main Camera");

			cameras[0] = mainCamera;
		}


		// Switch to next camera based total camera counts
		public void NextCamera()
		{
			if (currentCamera < cameras.Length - 1)
				currentCamera++;
			else
				currentCamera = 0;

			SelectCamera(currentCamera);
		}

		// Diactivate all cameras and activate current selected
		public void SelectCamera(int id)
		{
			if (cameras == null || cameras.Length == 0)
				return;

			if (!mainCamera)
				mainCamera = GameObject.Find("Main Camera");

			if (cameras[0] == null && mainCamera)
				cameras[0] = mainCamera;

			if (id < 0 || id >= cameras.Length || cameras[id] == null)
				return;

			for (int a = 0; a < cameras.Length; a++)
			{
				if (!cameras[a])
					continue;

				cameras[a].SetActive(false);
				var listener = cameras[a].GetComponent<AudioListener>();
				if (listener)
					listener.enabled = false;
				var cam = cameras[a].GetComponent<Camera>();
				if (cam)
					cam.enabled = false;
			}

			cameras[id].SetActive(true);
			var activeListener = cameras[id].GetComponent<AudioListener>();
			if (activeListener)
				activeListener.enabled = true;
			var activeCamera = cameras[id].GetComponent<Camera>();
			if (!activeCamera)
				return;

			activeCamera.enabled = true;

			if (PlayerPrefs.GetInt("Reflection") == 0)
				activeCamera.renderingPath = RenderingPath.Forward;
			else
				activeCamera.renderingPath = RenderingPath.DeferredShading;
		}
	}
}