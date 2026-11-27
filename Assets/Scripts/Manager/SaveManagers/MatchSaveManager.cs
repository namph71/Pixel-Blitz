using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Tạo Class bọc này để JsonUtility hiểu được cái List
[System.Serializable]
public class MatchDataWrapper
{
    public List<MatchData> list = new List<MatchData>();
}

public class MatchSaveManager : MonoBehaviour
{
    public const string STATUS_VICTORY = "Victory";
    public const string STATUS_DEFEAT = "Defeat";
    private const int MAX_HISTORY = 100; // Giữ tối đa 100 trận gần nhất

    public MatchDataWrapper userMatchData = new MatchDataWrapper(); // Profile UI sẽ đọc nên để public
    public static MatchSaveManager instance;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(this.gameObject);
        }
    }

    private void Start()
    {
        ReloadForCurrentAccount();
    }

    /// <summary>
    /// Đọc lại lịch sử đấu của tài khoản hiện tại.
    /// AccountSaveManager.LoadAccounts() gọi hàm này mỗi khi đổi tài khoản.
    /// </summary>
    public void ReloadForCurrentAccount()
    {
        userMatchData = new MatchDataWrapper();

        UserData currentAcc = AccountSaveManager.CurrentAccount;
        if (currentAcc == null) return;

        MigrateOldMatchHistory(currentAcc);

        if (!string.IsNullOrEmpty(currentAcc.userMatchDataKey))
        {
            MatchDataWrapper loaded = null;
            try
            {
                loaded = JsonUtility.FromJson<MatchDataWrapper>(currentAcc.userMatchDataKey);
            }
            catch (System.Exception e)
            {
                Debug.LogWarning("[MatchSaveManager] JSON lịch sử đấu bị hỏng, tạo mới: " + e.Message);
            }
            // JSON hỏng hoặc rỗng thì giữ dữ liệu mới
            if (loaded != null && loaded.list != null) userMatchData = loaded;
        }
    }

    /// <summary>
    /// Chuyển lịch sử đấu kiểu cũ (key chung trong PlayerPrefs) vào tài khoản hiện tại
    /// </summary>
    private void MigrateOldMatchHistory(UserData currentAcc)
    {
        if (string.IsNullOrEmpty(currentAcc.userMatchDataKey) && PlayerPrefs.HasKey(UserDataKey.MATCHHISTORY_KEY))
        {
            string oldJson = PlayerPrefs.GetString(UserDataKey.MATCHHISTORY_KEY);
            currentAcc.userMatchDataKey = oldJson; // Đẩy sang acc hiện tại
            // Xóa key chung cũ đi để dọn rác hệ thống
            PlayerPrefs.DeleteKey(UserDataKey.MATCHHISTORY_KEY);
            PlayerPrefs.Save();
            if (AccountSaveManager.instance != null) AccountSaveManager.instance.SaveAccounts();
            Debug.Log("[MatchSaveManager] Đã di trú MatchHistory cũ vào tài khoản: " + currentAcc.Username);
        }
    }

    /// <summary>
    /// Ghi lịch sử đấu vào tài khoản hiện tại và lưu xuống máy
    /// </summary>
    private void SaveMatchData()
    {
        UserData currentAcc = AccountSaveManager.CurrentAccount;
        if (currentAcc == null || AccountSaveManager.instance == null) return;
        currentAcc.userMatchDataKey = JsonUtility.ToJson(userMatchData);
        AccountSaveManager.instance.SaveAccounts();
    }

    /// <summary>
    /// Trận cuối cùng trong lịch sử, null nếu chưa có trận nào
    /// </summary>
    private MatchData GetLastMatch()
    {
        if (userMatchData == null || userMatchData.list == null || userMatchData.list.Count == 0) return null;
        return userMatchData.list[userMatchData.list.Count - 1];
    }

    /// <summary>
    /// Thêm trận mới, xoá bớt trận cũ nhất nếu vượt giới hạn
    /// </summary>
    private void AddMatch(MatchData match)
    {
        userMatchData.list.Add(match);
        while (userMatchData.list.Count > MAX_HISTORY)
        {
            userMatchData.list.RemoveAt(0);
        }
    }

    private static string FormatTime(int seconds)
    {
        if (seconds < 0) seconds = 0;
        return (seconds / 60).ToString("D2") + ":" + (seconds % 60).ToString("D2");
    }

    /// <summary>
    /// kiểm tra xem nhóm mapData và loadout có đúng bằng với matchData không
    /// </summary>
    private bool isTheSameRound(MapData mapData, List<CharacterInfomation> loadout, MatchData matchData)
    {
        if (matchData.MapName == mapData.mapInformation.MapName && matchData.Gamemode == mapData.gamemode.name)
        {
            if (loadout.Count != matchData.CharacterLoadout.Count)
            {
                return false;
            }
            foreach (CharacterInfomation character1 in loadout)
            {
                bool isFound = false;
                foreach (CharacterName character2 in matchData.CharacterLoadout)
                {
                    if (character1.characterData.characterID == character2)
                    {
                        isFound = true;
                        break;
                    }
                }
                if (!isFound)
                {
                    return false;
                }
            }
            return true;
        }
        return false;
    }

    public void CreateMatch(MapData mapData, List<CharacterInfomation> loadout)
    {
        UserData currentAcc = AccountSaveManager.CurrentAccount;
        if (currentAcc == null)
        {
            Debug.LogWarning("[MatchSaveManager] CreateMatch nhưng chưa có tài khoản");
            return;
        }

        MatchData lastMatch = GetLastMatch();
        if (lastMatch != null && lastMatch.Status == STATUS_DEFEAT && isTheSameRound(mapData, loadout, lastMatch))
        {
            lastMatch.Attempted++;
            SaveMatchData();
            return;
        }

        MatchData matchData = new MatchData();
        matchData.MapName = mapData.mapInformation.MapName;
        matchData.Gamemode = mapData.gamemode.name;
        foreach (CharacterInfomation character in loadout)
        {
            matchData.CharacterLoadout.Add(character.characterData.characterID);
        }
        matchData.Status = STATUS_DEFEAT; // Thoát giữa trận = thua
        matchData.Attempted = 1;
        matchData.TimePlayed = FormatTime(0);
        AddMatch(matchData);
        currentAcc.RoundTimes++;
        SaveMatchData();
    }

    public void RestartMatch()
    {
        UserData currentAcc = AccountSaveManager.CurrentAccount;
        MatchData lastMatch = GetLastMatch();
        if (currentAcc == null || lastMatch == null)
        {
            Debug.LogWarning("[MatchSaveManager] RestartMatch nhưng chưa có tài khoản hoặc chưa có trận nào");
            return;
        }

        if (lastMatch.Status == STATUS_DEFEAT)
        {
            lastMatch.Attempted++;
            SaveMatchData();
            return;
        }

        MatchData newMatch = new MatchData();
        newMatch.MapName = lastMatch.MapName;
        newMatch.Gamemode = lastMatch.Gamemode;
        foreach (CharacterName character in lastMatch.CharacterLoadout)
        {
            newMatch.CharacterLoadout.Add(character);
        }
        newMatch.Status = STATUS_DEFEAT;
        newMatch.Attempted = 1;
        newMatch.TimePlayed = FormatTime(0);
        AddMatch(newMatch);
        currentAcc.RoundTimes++;
        SaveMatchData();
    }

    public void UpdateCurrentMatch(bool doVictory, int timePlayed)
    {
        UserData currentAcc = AccountSaveManager.CurrentAccount;
        // Giữ tham chiếu trận hiện tại TRƯỚC khi xoá, tránh truy cập list rỗng
        MatchData currentMatch = GetLastMatch();
        if (currentAcc == null || currentMatch == null) return;

        if (timePlayed == 0) // Không chơi thì không tính
        {
            if (currentMatch.Attempted <= 1)
            {
                userMatchData.list.RemoveAt(userMatchData.list.Count - 1);
                currentAcc.RoundTimes = DecreaseCounter(currentAcc.RoundTimes, "RoundTimes");
            }
            else
            {
                currentMatch.Attempted--;
            }
            currentAcc.AttemptTimes = DecreaseCounter(currentAcc.AttemptTimes, "AttemptTimes");
            // Huỷ đúng loadout của trận vừa bị huỷ (không phải trận trước đó)
            foreach (CharacterName character in currentMatch.CharacterLoadout)
            {
                currentAcc.userCharacterData.CancelCharacter(character);
            }
        }
        else
        {
            currentMatch.Status = doVictory ? STATUS_VICTORY : STATUS_DEFEAT;
            currentMatch.TimePlayed = FormatTime(timePlayed);
        }

        // Lưu trong cả 2 trường hợp để dữ liệu không lệch khi thoát game
        SaveMatchData();
    }

    /// <summary>
    /// Giảm bộ đếm nhưng không cho âm. Nếu sắp âm thì báo cảnh báo vì nghĩa là có chỗ quên tăng.
    /// </summary>
    private int DecreaseCounter(int counter, string counterName)
    {
        if (counter > 0) return counter - 1;
        Debug.LogWarning($"[MatchSaveManager] {counterName} đã bằng 0 mà vẫn bị trừ, kiểm tra chỗ tăng {counterName}");
        return 0;
    }
}