//______________________________________________
// ALIyerEdon
// https://assetstore.unity.com/publishers/23606
//______________________________________________

using UnityEngine;
using System.Collections;
using ALIyerEdon;

namespace ALIyerEdon
{
	public class InputSystem : MonoBehaviour
	{

		[HideInInspector] public bool canControl = false;

		[Tooltip("Automatically switch between keyboard and mobile controls based on the running platform")]
		public bool autoSwitchPlatform = true;
		// Select control type => Touch or keyboard
		[Tooltip("Keyboard for pc and mobile for touch platforms")]
		public InputType controlType;


		EasyCarController controller;
		RCC_PlayerBridge rccPlayer;


		float motorInput, steerInput;
		bool handBrake;

		[Header("Components")]
		ALIyerEdon.Joystick vJoystick;
		bool sWheelControl;

		public GameObject joystick;
		public GameObject arrowKeys;

		// Accelerometer controlling
		[Header("Accelerometer")]
		public float accelSensibility = 10f;
		public float accelSmooth = 0.5f;
		Vector3 curAc;
		bool accelInput;

		[Header("Keyboard Keys")]
		public KeyCode CameraSwitch = KeyCode.C;
		public KeyCode HandBrake = KeyCode.Space;
		public KeyCode Nitro = KeyCode.LeftShift;
		public KeyCode Pause = KeyCode.Escape;

		IEnumerator Start()
		{
			if (PlayerPrefs.GetFloat("accelSensibility") == 0)
				PlayerPrefs.SetFloat("accelSensibility", 10f);


			vJoystick = joystick.GetComponent<ALIyerEdon.Joystick>();

			if (autoSwitchPlatform)
			{
#if UNITY_EDITOR || UNITY_WEBGL || UNITY_STANDALONE || UNITY_WSA || UNITY_64
				controlType = InputType.Keyboard;
#else
						controlType = InputType.Mobile;			
#endif
			}

			if (PlayerPrefs.GetInt("ControlType") == 0)
			{
				joystick.SetActive(false);
				arrowKeys.SetActive(true);
			}
			if (PlayerPrefs.GetInt("ControlType") == 1)
			{
				joystick.SetActive(true);
				arrowKeys.SetActive(false);
				sWheelControl = true;
			}
			if (PlayerPrefs.GetInt("ControlType") == 2)
			{
				joystick.SetActive(false);
				arrowKeys.SetActive(false);
				accelInput = true;
			}



			accelSensibility = PlayerPrefs.GetFloat("accelSensibility");

			yield return new WaitForEndOfFrame();

			GameObject player = null;
			float timeout = 10f;
			while (!player && timeout > 0f)
			{
				player = RCC_PlayerBridge.FindLocalPlayerObject();
				if (!player)
				{
					timeout -= Time.deltaTime;
					yield return null;
				}
			}

			if (!player)
				yield break;

			rccPlayer = player.GetComponent<RCC_PlayerBridge>();
			if (rccPlayer)
			{
				var carAI = player.GetComponent<Car_AI>();
				if (carAI)
					carAI.enabled = false;

				yield break;
			}

			controller = player.GetComponent<EasyCarController>();

			var easyCarAI = player.GetComponent<Car_AI>();
			if (easyCarAI)
				easyCarAI.enabled = false;
		}

		public void RefreshLocalPlayer()
		{
			rccPlayer = null;
			controller = null;
			TryBindLocalPlayer();
		}

		void TryBindLocalPlayer()
		{
			var player = RCC_PlayerBridge.FindLocalPlayerObject();
			if (!player)
				return;

			rccPlayer = player.GetComponent<RCC_PlayerBridge>();
			if (rccPlayer)
			{
				var carAI = player.GetComponent<Car_AI>();
				if (carAI)
					carAI.enabled = false;
				return;
			}

			controller = player.GetComponent<EasyCarController>();
			var easyCarAI = player.GetComponent<Car_AI>();
			if (easyCarAI)
				easyCarAI.enabled = false;
		}

		bool IsInputBound()
		{
			GameObject player = RCC_PlayerBridge.FindLocalPlayerObject();
			if (!player)
				return !rccPlayer && !controller;

			if (rccPlayer)
				return rccPlayer.gameObject == player;

			if (controller)
				return controller.gameObject == player;

			return false;
		}

		void Update()
		{
			if (!IsInputBound())
				TryBindLocalPlayer();

			if ((!controller && !rccPlayer) || !canControl)
				return;

			if (accelInput)
			{
				// Controll steering (mobile)	
				// 		
				if (Input.acceleration.x > 0.2f || Input.acceleration.x < -0.2f)
				{
					steerInput = Input.acceleration.x * Time.deltaTime * accelSensibility;
				}
				else
				{
					steerInput = 0;
				}

			}

			if (sWheelControl)
				steerInput = vJoystick.GetHorizontal(0) * Time.deltaTime * 23;


			if (controlType == InputType.Keyboard)
			{

				motorInput = Input.GetAxis("Vertical");

				steerInput = Input.GetAxis("Horizontal");

				if (Input.GetKey(HandBrake))
					handBrake = true;
				else
					handBrake = false;


				if (Input.GetKeyDown(CameraSwitch))
					FindObjectOfType<CameraSwitch>().NextCamera();

				if (Input.GetKeyDown(Pause))
					FindObjectOfType<Pause_Menu>().Pause();
			}

			if (rccPlayer)
			{
				float nosInput = 0f;

				if (rccPlayer.NitroAllowed())
				{
					if (controlType == InputType.Keyboard)
						nosInput = Input.GetKey(Nitro) ? 1f : 0f;
					else
						nosInput = rccPlayer.GetNosInputForFrame();
				}

				rccPlayer.SetNosInput(nosInput);
				rccPlayer.ApplyInputs(motorInput, steerInput, handBrake);
			}
			else if (controller)
				controller.Move(motorInput, steerInput, handBrake);

		}

		public void Throttle()
		{
			if (controlType == InputType.Mobile)
				motorInput = 1f;
		}

		public void ThrottleRelease()
		{
			if (controlType == InputType.Mobile)
				motorInput = 0;
		}

		public void Steer(bool state)
		{
			if (controlType == InputType.Mobile)
			{
				if (state)
					steerInput = Mathf.Lerp(steerInput, 1f, Time.deltaTime * 25);
				else
					steerInput = Mathf.Lerp(steerInput, -1f, Time.deltaTime * 25);
			}
		}

		public void SteerRelease()
		{
			if (controlType == InputType.Mobile)
				steerInput = 0;

		}

		public void Brake(bool state)
		{
			if (controlType == InputType.Mobile)
			{
				if (state)
					motorInput = -1f;
				else
					motorInput = 0;
			}
		}

		public void Hand_Brake(bool state)
		{
			handBrake = state;
		}

		public void LoadLevel(string name)
		{
			UnityEngine.SceneManagement.SceneManager.LoadScene(name);
		}

		public void Pause_Game()
		{
			FindObjectOfType<Pause_Menu>().Pause();
		}

		public void Switch_Camera()
		{
			FindObjectOfType<CameraSwitch>().NextCamera();
		}
	}
}
