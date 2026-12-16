using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace IsometricMobile.Kitchen
{
	/// <summary>
	/// Tombol HUD + Popup untuk mengatur harga jual tiap menu yang sudah terbuka
	/// agar sesuai dengan kualitas masakan & menjaga reputasi warung.
	/// </summary>
	public class MenuPriceUI : MonoBehaviour
	{
		private const int PriceStep = 500;

		private MenuProgressionManager _menu;
		private GameObject _modalRoot;
		private Transform _listContainer;
		private Text _headerInfoText;
		private readonly List<GameObject> _rows = new List<GameObject>();

		public static MenuPriceUI Create(Transform canvas, MenuProgressionManager menu)
		{
			GameObject root = new GameObject("MenuPriceUI");
			root.transform.SetParent(canvas, false);
			RectTransform rt = root.AddComponent<RectTransform>();
			RuntimeUiFactory.Stretch(rt);

			MenuPriceUI ui = root.AddComponent<MenuPriceUI>();
			ui.Build(menu);
			return ui;
		}

		private void Build(MenuProgressionManager menu)
		{
			_menu = menu;

			// 1. Tombol kecil di HUD kanan atas untuk membuka popup atur harga
			Button openBtn = RuntimeUiFactory.CreateButton(
				transform,
				"OpenMenuPriceBtn",
				"ATUR HARGA",
				new Color(0.16f, 0.50f, 0.34f, 0.92f),
				out Text openLabel);
			openLabel.fontSize = 18;
			RuntimeUiFactory.SetRect(
				openBtn.GetComponent<RectTransform>(),
				new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
				new Vector2(-36f, -110f), new Vector2(180f, 48f));
			openBtn.onClick.AddListener(OpenPopup);

			// 2. Panel Modal Popup (tersembunyi saat awal)
			Image overlay = RuntimeUiFactory.CreateImage(
				transform, "PriceModalOverlay", new Color(0f, 0f, 0f, 0.65f), raycastTarget: true);
			RuntimeUiFactory.Stretch(overlay.rectTransform);
			_modalRoot = overlay.gameObject;

			Image card = RuntimeUiFactory.CreateImage(
				overlay.transform, "PriceModalCard", new Color(0.11f, 0.13f, 0.18f, 0.96f), raycastTarget: true);
			RuntimeUiFactory.SetRect(
				card.rectTransform,
				new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f),
				Vector2.zero, new Vector2(680f, 520f));

			Text title = RuntimeUiFactory.CreateText(
				card.transform, "Title", "ATUR HARGA MENU", 26, new Color(0.98f, 0.85f, 0.36f), TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(
				title.rectTransform,
				new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
				new Vector2(24f, -18f), new Vector2(-140f, 40f));

			_headerInfoText = RuntimeUiFactory.CreateText(
				card.transform, "SkillInfo", "Skill Masak Lv. 1", 17, new Color(0.76f, 0.86f, 0.96f), TextAnchor.MiddleLeft);
			RuntimeUiFactory.SetRect(
				_headerInfoText.rectTransform,
				new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
				new Vector2(24f, -56f), new Vector2(-48f, 28f));

			Button closeBtn = RuntimeUiFactory.CreateButton(
				card.transform, "CloseBtn", "X", new Color(0.75f, 0.24f, 0.24f, 1f), out Text closeLbl);
			closeLbl.fontSize = 20;
			RuntimeUiFactory.SetRect(
				closeBtn.GetComponent<RectTransform>(),
				new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(1f, 1f),
				new Vector2(-18f, -16f), new Vector2(46f, 42f));
			closeBtn.onClick.AddListener(ClosePopup);

			// Container daftar menu
			RectTransform listRect = RuntimeUiFactory.CreateRect(card.transform, "MenuList");
			RuntimeUiFactory.SetRect(
				listRect,
				new Vector2(0f, 0f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
				new Vector2(0f, -96f), new Vector2(-36f, -112f));
			_listContainer = listRect;

			_modalRoot.SetActive(false);
		}

		public void OpenPopup()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
			RefreshRows();
			_modalRoot.SetActive(true);
		}

		public void ClosePopup()
		{
			AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiClick, 0.65f);
			_modalRoot.SetActive(false);
		}

		private void RefreshRows()
		{
			for (int i = 0; i < _rows.Count; i++) Destroy(_rows[i]);
			_rows.Clear();

			var qSys = CookingQualitySystem.Instance;
			if (qSys != null)
			{
				string expTxt = qSys.IsMaxLevel ? "MAX" : $"EXP {qSys.CurrentExp}/{qSys.ExpNeeded}";
				_headerInfoText.text = $"Skill Masak Lv.{qSys.SkillLevel} ({expTxt})  |  Sesuaikan harga agar reputasi aman";
			}

			if (_menu == null) return;
			RecipeDefinition[] recipes = _menu.GetUnlockedRecipes();
			if (recipes == null) return;

			for (int i = 0; i < recipes.Length; i++)
			{
				RecipeDefinition recipe = recipes[i];
				if (recipe == null) continue;

				int currentPrice = qSys != null
					? qSys.GetMenuPrice(recipe.RecipeId, recipe.SellPrice)
					: recipe.SellPrice;

				int fairEst = qSys != null
					? qSys.EvaluateCookedDish(IngredientStar.Biasa, recipe.SellPrice).FairPrice
					: recipe.SellPrice;

				Image rowBg = RuntimeUiFactory.CreateImage(
					_listContainer, $"Row_{recipe.RecipeId}", new Color(0.17f, 0.20f, 0.27f, 0.95f));
				RuntimeUiFactory.SetRect(
					rowBg.rectTransform,
					new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f),
					new Vector2(0f, -i * 68f), new Vector2(0f, 60f));
				_rows.Add(rowBg.gameObject);

				Color statusCol = Color.white;
				string statusTxt = qSys != null
					? qSys.GetPriceStatusLabel(recipe, out statusCol)
					: $"Wajar (★1): Rp{fairEst:N0}";

				Text nameTxt = RuntimeUiFactory.CreateText(
					rowBg.transform, "Name",
					$"{recipe.DisplayName}\n{statusTxt}",
					15, statusCol, TextAnchor.MiddleLeft);
				RuntimeUiFactory.SetRect(
					nameTxt.rectTransform,
					new Vector2(0f, 0f), new Vector2(0.52f, 1f), new Vector2(0f, 0.5f),
					new Vector2(14f, 0f), Vector2.zero);

				Text priceTxt = RuntimeUiFactory.CreateText(
					rowBg.transform, "Price", $"Rp{currentPrice:N0}",
					20, new Color(0.55f, 0.95f, 0.65f), TextAnchor.MiddleCenter);
				RuntimeUiFactory.SetRect(
					priceTxt.rectTransform,
					new Vector2(0.64f, 0f), new Vector2(0.84f, 1f), new Vector2(0.5f, 0.5f),
					Vector2.zero, Vector2.zero);

				Button minusBtn = RuntimeUiFactory.CreateButton(
					rowBg.transform, "Minus", "-500", new Color(0.68f, 0.30f, 0.26f, 1f), out Text mLbl);
				mLbl.fontSize = 16;
				RuntimeUiFactory.SetRect(
					minusBtn.GetComponent<RectTransform>(),
					new Vector2(0.54f, 0.5f), new Vector2(0.54f, 0.5f), new Vector2(0.5f, 0.5f),
					Vector2.zero, new Vector2(68f, 40f));

				Button plusBtn = RuntimeUiFactory.CreateButton(
					rowBg.transform, "Plus", "+500", new Color(0.22f, 0.56f, 0.36f, 1f), out Text pLbl);
				pLbl.fontSize = 16;
				RuntimeUiFactory.SetRect(
					plusBtn.GetComponent<RectTransform>(),
					new Vector2(0.92f, 0.5f), new Vector2(0.92f, 0.5f), new Vector2(0.5f, 0.5f),
					Vector2.zero, new Vector2(68f, 40f));

				RecipeDefinition captured = recipe;
				minusBtn.onClick.AddListener(() => AdjustPrice(captured, -PriceStep));
				plusBtn.onClick.AddListener(() => AdjustPrice(captured, +PriceStep));
			}
		}

		private void AdjustPrice(RecipeDefinition recipe, int delta)
		{
			var qSys = CookingQualitySystem.Instance;
			if (qSys == null || recipe == null)
			{
				AudioManager.Instance?.PlaySfx(AudioManager.Instance.uiError);
				return;
			}
			int cur = qSys.GetMenuPrice(recipe.RecipeId, recipe.SellPrice);
			qSys.SetMenuPrice(recipe.RecipeId, cur + delta);
			int updated = qSys.GetMenuPrice(recipe.RecipeId, recipe.SellPrice);
			AudioManager.Instance?.PlaySfx(updated != cur ? AudioManager.Instance.uiClick : AudioManager.Instance.uiError, updated != cur ? 0.65f : 1f);
			RefreshRows();
		}
	}
}