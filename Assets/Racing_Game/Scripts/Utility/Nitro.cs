//______________________________________________

// ALIyerEdon

// https://assetstore.unity.com/publishers/23606

//______________________________________________



using System.Collections;

using System.Collections.Generic;

using UnityEngine;

using UnityEngine.UI;



namespace ALIyerEdon

{

    public class Nitro : MonoBehaviour

    {

        public Image nitroSliderMobile;

        public Image nitroSliderPC;



        public GameObject mobileUI;

        public GameObject PcUI;





        Rigidbody carRigidbody;

        EasyCarController carController;

        Nitro_Feature nitroController;

        RCC_PlayerBridge rccPlayer;

        InputSystem inputSystem;

            

        bool nitroState = false;

        bool PC_Mode;

        float mass = 0;

        IEnumerator Start()
        {
            GameObject player = null;
            float timeout = 15f;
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

            if (rccPlayer && rccPlayer.HasNitro)

            {

                StartCoroutine(Init_RCC_Nitro());

                yield break;

            }



            Nitro_Feature nitroFeature = player.GetComponent<Nitro_Feature>();



            if (!nitroFeature || !nitroFeature.enableNitro)

            {

                mobileUI.SetActive(false);

                PcUI.SetActive(false);

            }

            else

            {

                StartCoroutine(Init_Nitro());

            }

        }



        IEnumerator Init_RCC_Nitro()

        {

            yield return new WaitForEndOfFrame();



            inputSystem = FindObjectOfType<InputSystem>();



            if (inputSystem.controlType == InputType.Keyboard)

            {

                PC_Mode = true;

                mobileUI.SetActive(false);

                PcUI.SetActive(true);

            }

            else

            {

                PC_Mode = false;

                mobileUI.SetActive(true);

                PcUI.SetActive(false);

            }

        }



        IEnumerator Init_Nitro()

        {

            yield return new WaitForEndOfFrame();

            GameObject player = RCC_PlayerBridge.FindLocalPlayerObject();
            if (!player)
                yield break;

            carController = player.GetComponent<EasyCarController>();

            if (!carController)

                yield break;



            carRigidbody = carController.GetComponent<Rigidbody>();

            mass = carRigidbody.mass;



            nitroController = carController.GetComponent<Nitro_Feature>();



            inputSystem = FindObjectOfType<InputSystem>();



            if (inputSystem.controlType == InputType.Keyboard)

            {

                PC_Mode = true;

                mobileUI.SetActive(false);

                PcUI.SetActive(true);

            }

            if (inputSystem.controlType == InputType.Mobile)

            {

                PC_Mode = false;

                mobileUI.SetActive(true);

                PcUI.SetActive(false);

            }

        }



        bool EnsureRccPlayerBound()
        {
            GameObject player = RCC_PlayerBridge.FindLocalPlayerObject();
            if (!player)
            {
                rccPlayer = null;
                return false;
            }

            RCC_PlayerBridge bridge = player.GetComponent<RCC_PlayerBridge>();
            if (!bridge || !bridge.HasNitro)
            {
                rccPlayer = null;
                return false;
            }

            if (rccPlayer != bridge)
                rccPlayer = bridge;

            return true;
        }

        void Update()
        {
            if (!EnsureRccPlayerBound())
            {
                if (!carController || !nitroController || !nitroController.raceIsStarted)
                    return;
            }
            else
            {
                Update_RCC_Nitro();
                return;
            }



            if(PC_Mode)

            {

                if(Input.GetKey(inputSystem.Nitro))

                {

                    if (!carController || !nitroController.raceIsStarted)

                        return;



                    if (nitroController.Amount > 0)

                        nitroState = true;

                    else

                        nitroState = false;



                }

                if (Input.GetKeyUp(inputSystem.Nitro))

                {

                    if (!carController || !nitroController.raceIsStarted)

                        return;



                    nitroState = false;

                }

            }



            if (!nitroState && nitroController.Amount < 100)

            {

                nitroController.Amount += (nitroController.increaseRate * Time.deltaTime);



                if (nitroController.nitroSource.isPlaying)

                    nitroController.nitroSource.Stop();



                carController.nitro_Mode = false;



                carRigidbody.mass = mass;



                for (int a = 0; a < nitroController.nitroParticles.Length; a++)

                {

                    var emi = nitroController.nitroParticles[a].GetComponent<ParticleSystem>().emission;

                    emi.enabled = false;

                }

            }

            if (nitroState && nitroController.Amount > 0)

            {

                nitroController.Amount -= (nitroController.reduceRate * Time.deltaTime);



                // Reduce mass of the car at nitro mode to move faster !!!

                if(nitroController.nitroBoost == NitroBoostPower.X1)

                    carRigidbody.mass = mass / 2;

                if (nitroController.nitroBoost == NitroBoostPower.X2)

                    carRigidbody.mass = mass / 3;

                if (nitroController.nitroBoost == NitroBoostPower.X3)

                    carRigidbody.mass = mass / 4;



                if (!nitroController.nitroSource.isPlaying)

                    nitroController.nitroSource.Play();



                carController.nitro_Mode = true;



                for (int a = 0; a < nitroController.nitroParticles.Length; a++)

                {

                    var emi = nitroController.nitroParticles[a].GetComponent<ParticleSystem>().emission;

                    emi.enabled = true;

                }

            }

            if (nitroState && nitroController.Amount < 0)

            {

                if (nitroController.nitroSource.isPlaying)

                    nitroController.nitroSource.Stop();



                carController.nitro_Mode = false;



                carRigidbody.mass = mass;



                for (int a = 0; a < nitroController.nitroParticles.Length; a++)

                {

                    var emi = nitroController.nitroParticles[a].GetComponent<ParticleSystem>().emission;

                    emi.enabled = false;

                }

            }



            nitroSliderMobile.fillAmount = nitroController.Amount / 100;

            nitroSliderPC.fillAmount = nitroController.Amount / 100;

        }



        void Update_RCC_Nitro()
        {
            if (!rccPlayer)
                return;

            if (!rccPlayer.RaceStarted)
                return;



            if (!PC_Mode)

            {

                if (nitroState && rccPlayer.NitroAmountPercent > 0f)

                    rccPlayer.SetNosInput(1f);

                else

                    rccPlayer.SetNosInput(0f);

            }



            float amount = rccPlayer.NitroAmountPercent / 100f;

            nitroSliderMobile.fillAmount = amount;

            nitroSliderPC.fillAmount = amount;

        }



        public void Apply_Nitro()

        {

            if (rccPlayer)

            {

                if (!rccPlayer.RaceStarted)

                    return;



                nitroState = rccPlayer.NitroAmountPercent > 0f;

                return;

            }



            if (!PC_Mode)

            {

                if (!carController || !nitroController.raceIsStarted)

                    return;



                if (nitroController.Amount > 0)

                    nitroState = true;

                else

                    nitroState = false;



            }

        }

        public void Release_Nitro()

        {

            if (rccPlayer)

            {

                nitroState = false;

                rccPlayer.SetNosInput(0f);

                return;

            }



            if (!PC_Mode)

            {

                if (!carController || !nitroController.raceIsStarted)

                    return;



                nitroState = false;

            }

        }

    }

}


