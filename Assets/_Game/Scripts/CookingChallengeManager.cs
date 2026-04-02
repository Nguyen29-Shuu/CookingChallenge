using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CookingChallengeManager : MonoBehaviour
{
    [Header("Current Dish")]
    [SerializeField] private DishData currentDishData;

    [Header("UI")]
    [SerializeField] private CenterCookingPanelUI centerCookingPanelUI;
    [SerializeField] private ScoreResultBoxUI scoreResultBoxUI;
    [SerializeField] private HintsBoxUI hintsBoxUI;

    [Header("Selection")]
    [SerializeField] private CookingSelectionManager cookingSelectionManager;

    [Header("Technique")]
    [SerializeField] private bool correctTechniqueForNow = false;

    [Header("FX")]
    [SerializeField] private CookingFX cookingFX;
    [SerializeField] private float cookSubmitDelay = 0.8f;
    [SerializeField] private int successScoreThreshold = 80;

    private bool isCooking = false;

    private void Start()
    {
        RefreshCenterUI();
        RefreshHintsUI();
        RefreshPreviewScore();
    }

    private void Update()
    {
        if (!isCooking)
        {
            RefreshPreviewScore();
        }
    }

    public void RefreshCenterUI()
    {
        if (centerCookingPanelUI == null)
        {
            Debug.LogWarning("CenterCookingPanelUI is missing.");
            return;
        }

        if (currentDishData == null)
        {
            centerCookingPanelUI.ClearCenter();
            Debug.LogWarning("Current Dish Data is null.");
            return;
        }

        centerCookingPanelUI.BindDish(currentDishData);
    }

    public void RefreshHintsUI()// làm mới UI của hints, dựa trên dish hiện tại. Nếu dish null thì sẽ xóa hết hint đi, nếu có dish thì sẽ hiển thị hint dựa trên dish đó
    {
        if (hintsBoxUI == null)
        {
            Debug.LogWarning("HintsBoxUI is missing.");
            return;
        }

        if (currentDishData == null)
        {
            hintsBoxUI.ClearUI();
            return;
        }

        hintsBoxUI.BindDish(currentDishData);
    }

    public void RefreshPreviewScore()// làm mới điểm dự kiến hiển thị trên center UI, dựa trên những nguyên liệu và gia vị đã chọn, và kỹ thuật hiện tại. Nếu thiếu dữ liệu cần thiết thì sẽ không hiển thị điểm dự kiến
    {
        if (centerCookingPanelUI == null) return;
        if (currentDishData == null) return;
        if (cookingSelectionManager == null) return;

        List<SelectableIngredientCard> selectedIngredients = cookingSelectionManager.GetSelectedIngredientCards();
        List<SelectableIngredientCard> selectedSeasonings = cookingSelectionManager.GetSelectedSeasoningCards();

        CookingScoreResult previewResult = CookingScoreCalculator.Evaluate(
            currentDishData,
            selectedIngredients,
            selectedSeasonings,
            correctTechniqueForNow
        );

        centerCookingPanelUI.SetCookSubmitScore(previewResult.finalScore);
    }

    public void OnClickCookSubmit()
    {
        if (isCooking)
        {
            Debug.Log("Already cooking. Please wait.");
            return;
        }

        if (currentDishData == null)
        {
            Debug.LogWarning("Current dish data is missing.");
            return;
        }

        if (cookingSelectionManager == null)
        {
            Debug.LogWarning("CookingSelectionManager is missing.");
            return;
        }

        if (scoreResultBoxUI == null)
        {
            Debug.LogWarning("ScoreResultBoxUI is missing.");
            return;
        }

        StartCoroutine(CookSubmitRoutine());
    }
    public void OnClickClaimReward()// sự kiện khi người chơi nhấn nút nhận thưởng sau khi nấu ăn xong, sẽ phát âm thanh thưởng, và hiển thị log (sau này sẽ thêm phần thưởng vào player data)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCoinReward();

        Debug.Log("Claim Reward clicked.");
    }

    private IEnumerator CookSubmitRoutine()// quy trình khi người chơi nhấn nút nấu ăn, sẽ có hiệu ứng nấu ăn, sau đó hiển thị kết quả điểm số và phần thưởng dựa trên những nguyên liệu, gia vị đã chọn và kỹ thuật hiện tại
    {
        isCooking = true;

        if (AudioManager.Instance != null)
            AudioManager.Instance.PlayCookStart();// phát âm thanh bắt đầu nấu ăn, để tạo cảm giác đã nấn nút nấu ăn

        if (cookingFX != null)// phát hiệu ứng nấu ăn, để tạo cảm giác đã nấn nút nấu ăn, và đang trong quá trình n
            cookingFX.PlayCookFX();

        yield return new WaitForSeconds(cookSubmitDelay);// đợi một khoảng thời gian để hiệu ứng nấu ăn diễn ra, sau đó mới tính điểm và hiển thị kết quả

        List<SelectableIngredientCard> selectedIngredients = cookingSelectionManager.GetSelectedIngredientCards();
        List<SelectableIngredientCard> selectedSeasonings = cookingSelectionManager.GetSelectedSeasoningCards();

        CookingScoreResult result = CookingScoreCalculator.Evaluate(
            currentDishData,
            selectedIngredients,
            selectedSeasonings,
            correctTechniqueForNow
        );// tính điểm dựa trên dish hiện tại, những nguyên liệu và gia vị đã chọn, và kỹ thuật hiện tại

        scoreResultBoxUI.ShowResult(result);

        if (centerCookingPanelUI != null)
            centerCookingPanelUI.SetCookSubmitScore(result.finalScore);

        if (cookingFX != null)
            cookingFX.PlayResultFX();

        if (AudioManager.Instance != null)
        {
            if (result.finalScore >= successScoreThreshold)
                AudioManager.Instance.PlaySuccess();
        }
        for (int i = 0; i < KitchenTransferManager.Instance.GetTransferredItems().Count; i++)
        {
            Debug.Log("Transferred Item: " + KitchenTransferManager.Instance.GetTransferredItems()[i].Key+ " x" + KitchenTransferManager.Instance.GetTransferredItems()[i].Value);
            Debug.Log("Transferred name item: " + inventoryLookup.TryGetValue(KitchenTransferManager.Instance.GetTransferredItems()[i].Key, out InventoryItemData inventoryItem) ? inventoryItem.displayName : "Unknown");
        }
        for (int i = 0; i < selectedIngredients.Count; i++)
        {
            Debug.Log("Selected Ingredient: " + selectedIngredients[i].GetItemName());
        }


        Debug.Log("=== COOK SUBMIT RESULT ===");
        Debug.Log("Ingredient Vector: " + result.ingredientVector);
        Debug.Log("Seasoning Vector: " + result.seasoningVector);
        Debug.Log("Total Vector: " + result.totalVector);
        Debug.Log("Ingredient Score: " + result.ingredientScore);
        Debug.Log("Seasoning Score: " + result.seasoningScore);
        Debug.Log("Base Score: " + result.baseScore);
        Debug.Log("Rare Bonus: " + result.rareBonus);
        Debug.Log("Technique Bonus: " + result.techniqueBonus);
        Debug.Log("Final Score: " + result.finalScore);
        Debug.Log("Reward: Gold +" + result.goldReward + ", Gems +" + result.gemReward + ", Rank +" + result.rankPointReward);

        isCooking = false;
    }
}