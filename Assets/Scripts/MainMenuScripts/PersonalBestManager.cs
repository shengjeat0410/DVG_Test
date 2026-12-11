using UnityEngine;
using UnityEngine.UI;
using TMPro;
using StarType = ResultSystem.StarType;

public class PersonalBestManager : MonoBehaviour
{
    [Header("Records UI")]
    public GameObject recordsPanel;
    public Image bestStarImage;
    public TMP_Text bestRankText;
    public TMP_Text bestGemsText;
    public TMP_Text bestTimeText;

    [Header("Star Sprites")]
    public Sprite goldStarSprite;
    public Sprite diamondStarSprite;
    public Sprite failedStarSprite;

    [Header("Game Settings")]
    public int totalGems = 15;

    private void Start()
    {
        recordsPanel.SetActive(false);
        RefreshRecords();
    }

    public void OpenRecords()
    {
        RefreshRecords();
        recordsPanel.SetActive(true);
    }

    public void CloseRecords()
    {
        recordsPanel.SetActive(false);
    }

    public void RefreshRecords()
    {
        int starValue = PlayerPrefs.GetInt("PersonalBestRank", 0);
        StarType bestStar = (StarType)starValue;

        // Star image with sprite
        if (bestStarImage != null)
        {
            Sprite starSprite = bestStar switch
            {
                StarType.Diamond => diamondStarSprite,
                StarType.Gold => goldStarSprite,
                StarType.None => failedStarSprite,
                _ => null
            };

            if (starSprite != null)
            {
                bestStarImage.sprite = starSprite;
                bestStarImage.color = Color.white;
                bestStarImage.enabled = true;
                bestStarImage.rectTransform.sizeDelta = new Vector2(100f, 112f);
            }
            else
            {
                bestStarImage.enabled = false;
            }
        }

        // Fallback text display
        if (bestRankText != null)
        {
            bool showFallback = bestStarImage == null ||
                               (bestStar == StarType.Diamond && diamondStarSprite == null) ||
                               (bestStar == StarType.Gold && goldStarSprite == null) ||
                               (bestStar == StarType.None && failedStarSprite == null);

            bestRankText.gameObject.SetActive(showFallback);
            if (showFallback)
                bestRankText.text = StarToIcon(bestStar);
        }

        if (PlayerPrefs.HasKey("PersonalBestGems"))
        {
            int gems = PlayerPrefs.GetInt("PersonalBestGems");
            bestGemsText.text = $"{gems} / {totalGems}";
        }
        else
        {
            bestGemsText.text = $"-- / {totalGems}";
        }

        if (PlayerPrefs.HasKey("PersonalBestTime"))
        {
            float time = PlayerPrefs.GetFloat("PersonalBestTime");
            int totalSeconds = Mathf.CeilToInt(time);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;
            bestTimeText.text = $"{minutes:00}:{seconds:00}";
        }
        else
        {
            bestTimeText.text = "--:--";
        }
    }

    public static void ClearRecords()
    {
        PlayerPrefs.DeleteKey("PersonalBestRank");
        PlayerPrefs.DeleteKey("PersonalBestGems");
        PlayerPrefs.DeleteKey("PersonalBestTime");
        PlayerPrefs.Save();
    }

    // Save successful game results.
    public static bool SaveResult(
        StarType star,
        int gems,
        int remainingSeconds)
    {
        // Do not record failed attempts (no star).
        if (star == StarType.None)
            return false;

        bool newRecord = false;

        // Best Star
        int previousStarValue = PlayerPrefs.GetInt("PersonalBestRank", 0);
        StarType previousStar = (StarType)previousStarValue;

        if ((int)star > previousStarValue)
        {
            PlayerPrefs.SetInt("PersonalBestRank", (int)star);
            newRecord = true;
        }

        // Most Gems Collected
        int previousGems = PlayerPrefs.GetInt("PersonalBestGems", -1);

        if (gems >= 0 && gems > previousGems)
        {
            PlayerPrefs.SetInt("PersonalBestGems", gems);
            newRecord = true;
        }

        // Best Time Left
        float previousTime = PlayerPrefs.GetFloat("PersonalBestTime", -1f);

        if (remainingSeconds >= 0 && remainingSeconds > previousTime)
        {
            PlayerPrefs.SetFloat("PersonalBestTime", remainingSeconds);
            newRecord = true;
        }

        if (newRecord)
        {
            PlayerPrefs.Save();
            Debug.Log("New Personal Best!");
        }

        return newRecord;
    }

    private static string StarToIcon(StarType star)
    {
        return star switch
        {
            StarType.Diamond => "◆",
            StarType.Gold => "★",
            _ => "—"
        };
    }
}