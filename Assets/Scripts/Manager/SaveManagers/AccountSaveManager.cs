using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AccountSaveManager : MonoBehaviour
{
    public static AccountSaveManager instance;
    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            LoadAccounts();
            // LoadAccounts có 3 công dụng
            // 1: lấy lại data người chơi từ json
            // 2: xác định danh tính người chơi
            // 3: tránh ghi đè dữ liệu
        }
        else
        {
            Destroy(this.gameObject);
        }
    }
    // Lưu data account
    public UserList UserAccounts;
    public static UserData CurrentAccount;

    public void SaveAccounts()
    {
        if (UserAccounts == null) return;
        string jsonData = JsonUtility.ToJson(UserAccounts);
        PlayerPrefs.SetString(UserDataKey.ACCOUNT_KEY, jsonData);
        PlayerPrefs.Save();
    }

    public void LoadAccounts()
    {
        UserAccounts = null;
        if (PlayerPrefs.HasKey(UserDataKey.ACCOUNT_KEY))
        {
            string jsonData = PlayerPrefs.GetString(UserDataKey.ACCOUNT_KEY);
            try
            {
                UserAccounts = JsonUtility.FromJson<UserList>(jsonData);
            }
            catch (System.Exception e)
            {
                Debug.LogError("[AccountSaveManager] JSON tài khoản bị hỏng: " + e.Message);
            }
        }
        if (UserAccounts == null) UserAccounts = new UserList();

        // Cài current account = account đã vào trước đó
        // Reset trước, nếu không tìm thấy username thì không được giữ tài khoản cũ
        CurrentAccount = null;
        if (PlayerPrefs.HasKey(UserDataKey.USERNAME_KEY) && UserAccounts.userDatas != null)
        {
            string savedUsername = PlayerPrefs.GetString(UserDataKey.USERNAME_KEY);
            for (int i = 0; i < UserAccounts.userDatas.Count; i++)
            {
                if (UserAccounts.userDatas[i].Username == savedUsername)
                {
                    CurrentAccount = UserAccounts.userDatas[i];
                    break;
                }
            }
        }

        ReloadAllForCurrentAccount();
    }

    /// <summary>
    /// Đổi tài khoản hiện tại (đăng nhập / đăng ký) và nạp lại toàn bộ dữ liệu theo tài khoản đó.
    /// Luôn dùng hàm này thay vì gán thẳng CurrentAccount.
    /// </summary>
    public void SetCurrentAccount(UserData account)
    {
        CurrentAccount = account;
        ReloadAllForCurrentAccount();
    }

    /// <summary>
    /// Nạp lại túi đồ, vũ khí, lịch sử đấu theo CurrentAccount
    /// </summary>
    private void ReloadAllForCurrentAccount()
    {
        // Load lại túi đồ của người chơi
        if (CharacterSaveManager.instance != null)
        {
            CharacterSaveManager.instance.ReloadUserCharacter();
        }
        // Load lại weapon của người chơi
        if (WeaponSaveManager.instance != null)
        {
            WeaponSaveManager.instance.ReloadUserWeapon();
        }
        // Load lại lịch sử đấu của người chơi
        if (MatchSaveManager.instance != null)
        {
            MatchSaveManager.instance.ReloadForCurrentAccount();
        }
    }
}