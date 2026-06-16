//______________________________________________
// ALIyerEdon
// https://assetstore.unity.com/publishers/23606
//______________________________________________

using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using ALIyerEdon;
using ALIyerEdon.Multiplayer;

namespace ALIyerEdon
{
	public class CarSelect : MonoBehaviour
	{

		// SpawnPoint
		public Transform spawnPoint;

		// Cars prefabs array
		public GameObject[] cars;

		// Each Car value
		public int[] carPrices;

		// Lock Icon,Shop window,Buy button
		public GameObject lockIcon, buyButton, Price, noEnoughScores;
		public GameObject purchaseUI;
		public GameObject colorPicker;

		// Display total scores
		public Text TotalScores;

		// Selected car ID
		[HideInInspector] public int ID;

		//TotalScore text, car value text
		public Text carPriceText;

		public LevelSelect levelSelect;

		// SetActive(true) loading window before start loading level
		public GameObject Loading;

		GameObject _previewCar;

		void Start()
		{
			ID = Mathf.Clamp(PlayerPrefs.GetInt("CarID"), 0, Mathf.Max(0, cars.Length - 1));
			PlayerPrefs.SetInt("CarID", ID);

			if (MultiplayerSession.UseMultiplayer)
				MultiplayerSession.LocalCarId = ID;

			TotalScores.text = "Total Scores : " + PlayerPrefs.GetInt("TotalScores").ToString();

			SpawnPreviewCar();
			StartCoroutine(ColorPanel_Check());
			RefreshCarUI();
		}

		public void NextCar()
		{
			if (ID < cars.Length - 1)
				ID++;

			PlayerPrefs.SetInt("CarID", ID);
			if (MultiplayerSession.UseMultiplayer)
				MultiplayerSession.LocalCarId = ID;

			SpawnPreviewCar();
			RefreshCarUI();
			StartCoroutine(ColorPanel_Check());
		}

		public void PrevCar()
		{
			if (ID > 0)
				ID--;

			PlayerPrefs.SetInt("CarID", ID);
			if (MultiplayerSession.UseMultiplayer)
				MultiplayerSession.LocalCarId = ID;

			SpawnPreviewCar();
			RefreshCarUI();
			StartCoroutine(ColorPanel_Check());
		}

		void SpawnPreviewCar()
		{
			DestroyPreviewCar();

			if (cars == null || cars.Length == 0 || !spawnPoint)
				return;

			ID = Mathf.Clamp(ID, 0, cars.Length - 1);
			GameObject prefab = cars[ID];
			if (!prefab)
				return;

			_previewCar = Instantiate(prefab, spawnPoint.position, spawnPoint.rotation);
		}

		void DestroyPreviewCar()
		{
			if (_previewCar)
			{
				Destroy(_previewCar);
				_previewCar = null;
			}

			// Legacy easy-car garage prefabs used the Player tag.
			GameObject legacy = GameObject.FindGameObjectWithTag("Player");
			if (legacy)
				Destroy(legacy);
		}

		void RefreshCarUI()
		{
			bool unlocked = PlayerPrefs.GetInt("Car" + ID.ToString()) == 3;

			if (lockIcon)
				lockIcon.SetActive(!unlocked);
			if (buyButton)
				buyButton.SetActive(!unlocked);
			if (Price)
				Price.SetActive(!unlocked);

			if (carPriceText)
				carPriceText.text = GetCarPrice(ID) + " $";
		}

		int GetCarPrice(int carIndex)
		{
			if (carPrices == null || carPrices.Length == 0)
				return 0;

			carIndex = Mathf.Clamp(carIndex, 0, carPrices.Length - 1);
			return carPrices[carIndex];
		}

		public void Buy_CurrentCar()
		{
			purchaseUI.SetActive(true);
		}

		public void BuyCar()
		{
			int price = GetCarPrice(ID);

			if (price <= PlayerPrefs.GetInt("TotalScores"))
			{
				PlayerPrefs.SetInt("Car" + ID.ToString(), 3);
				PlayerPrefs.SetInt("TotalScores", PlayerPrefs.GetInt("TotalScores") - price);

				lockIcon.SetActive(false);
				buyButton.SetActive(false);
				Price.SetActive(false);
				purchaseUI.SetActive(false);

				TotalScores.text = "Total Scores : " + PlayerPrefs.GetInt("TotalScores").ToString();
			}
			else
			{
				noEnoughScores.SetActive(true);
			}
		}

		public void SelectCar()
		{
			if (PlayerPrefs.GetInt("Car" + ID.ToString()) == 3)
			{
				PlayerPrefs.SetInt("CarID", ID);
				MultiplayerSession.LocalCarId = ID;

				Loading.SetActive(true);

				if (MultiplayerSession.UseMultiplayer)
				{
					MultiplayerSession.PrepareFromGarage();
					SceneManager.LoadSceneAsync("Lobby");
					return;
				}

				SceneManager.LoadSceneAsync(levelSelect.levelNames[PlayerPrefs.GetInt("LevelID")]);
			}
		}

		IEnumerator ColorPanel_Check()
        {
			yield return new WaitForEndOfFrame();

			if (FindObjectOfType<Car_Color>())
				colorPicker.SetActive(true);
			else
				colorPicker.SetActive(false);
		}
	}
}
