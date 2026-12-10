using System;
using UnityEngine;

namespace IsometricMobile.Kitchen
{
	[Serializable]
	public class ShopItemEntry
	{
		public IngredientDefinition ingredient;
		[Min(100)] public int price = 5000;
		public IngredientStar quality = IngredientStar.Biasa;
		[Tooltip("0 = tanpa batas. Khusus Kopdes isi misal 5 atau 10 untuk kuota subsidi per hari.")]
		[Min(0)] public int dailyQuota = 0;
	}

	/// <summary>
	/// Katalog toko (Warung Kelontong, Sayur 24 Jam, Minimarket, Kopdes).
	/// Buat 1 asset per toko lewat Create -> Isometric Kitchen -> Shop Catalog.
	/// </summary>
	[CreateAssetMenu(menuName = "Isometric Kitchen/Shop Catalog", fileName = "Shop_New")]
	public class ShopCatalogDefinition : ScriptableObject
	{
		[Header("Identitas Toko")]
		[SerializeField] private string shopName = "Warung Kelontong";
		[SerializeField] private bool is24Hours;
		[SerializeField, Range(0, 23)] private int openHour = 6;
		[SerializeField, Range(1, 24)] private int closeHour = 21;

		[Header("Khusus Kopdes (Easter Egg)")]
		[SerializeField] private bool isKopdes;
		[Tooltip("Jika dicentang, player butuh Kartu Anggota Kopdes untuk belanja di sini.")]
		[SerializeField] private bool requireKopdesCard;

		[Header("Daftar Barang & Harga")]
		[SerializeField] private ShopItemEntry[] items = new ShopItemEntry[0];

		public string ShopName => shopName;
		public bool Is24Hours => is24Hours;
		public int OpenHour => openHour;
		public int CloseHour => closeHour;
		public bool IsKopdes => isKopdes;
		public bool RequireKopdesCard => requireKopdesCard;
		public ShopItemEntry[] Items => items;

		public bool IsOpenAtHour(int currentHour)
		{
			if (is24Hours)
			{
				return true;
			}

			return currentHour >= openHour && currentHour < closeHour;
		}
	}
}