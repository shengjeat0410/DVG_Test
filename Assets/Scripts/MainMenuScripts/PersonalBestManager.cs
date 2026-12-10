using UnityEngine;
using TMPro;

public class PersonalBestManager : MonoBehaviour
{
    [Header("Records UI")]
    public GameObject recordsPanel;
    public TMP_Text bestRankText;
    public TMP_Text bestGemsText;
    public TMP_Text bestTimeText;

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
        bestRankText.text = PlayerPrefs.GetString(
            "PersonalBestRank", "--");

        if (PlayerPrefs.HasKey("PersonalBestGems"))
        {
            int gems = PlayerPrefs.GetInt(
                "PersonalBestGems");

            bestGemsText.text = gems + " / " + totalGems;
        }
        else
        {
            bestGemsText.text = "-- / " + totalGems;
        }

        if (PlayerPrefs.HasKey("PersonalBestTime"))
        {
            float time = PlayerPrefs.GetFloat(
                "PersonalBestTime");

            int totalSeconds = Mathf.CeilToInt(time);
            int minutes = totalSeconds / 60;
            int seconds = totalSeconds % 60;

            bestTimeText.text =
                $"{minutes:00}:{seconds:00}";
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
        string grade,
        int gems,
        int remainingSeconds)
    {
        // Do not record failed attempts.
        if (grade != "A" && grade != "A+")
            return false;

        bool newRecord = false;

        // Best Rank
        string previousRank = PlayerPrefs.GetString(
            "PersonalBestRank", "--");

        if (GetRankValue(grade) >
            GetRankValue(previousRank))
        {
            PlayerPrefs.SetString(
                "PersonalBestRank", grade);

            newRecord = true;
        }

        // Most Gems Collected
        int previousGems = PlayerPrefs.GetInt(
            "PersonalBestGems", -1);

        if (gems >= 0 && gems > previousGems)
        {
            PlayerPrefs.SetInt(
                "PersonalBestGems", gems);

            newRecord = true;
        }

        // Best Time Left
        float previousTime = PlayerPrefs.GetFloat(
            "PersonalBestTime", -1f);

        if (remainingSeconds >= 0 &&
            remainingSeconds > previousTime)
        {
            PlayerPrefs.SetFloat(
                "PersonalBestTime", remainingSeconds);

            newRecord = true;
        }

        if (newRecord)
        {
            PlayerPrefs.Save();
            Debug.Log("New Personal Best!");
        }

        return newRecord;
    }

    private static int GetRankValue(string grade)
    {
        switch (grade)
        {
            case "A+": return 2;
            case "A": return 1;
            default: return 0;
        }
    }
}