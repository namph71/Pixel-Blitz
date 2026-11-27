using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class Authenticator : MonoBehaviour
{
    public TMP_InputField username_Login;
    public TMP_InputField password_Login;
    public TMP_InputField username_Signup;
    public TMP_InputField password_Signup;
    public GameObject Text_Wrong;
    private UserData newUser;

    void Start()
    {
        Text_Wrong.SetActive(false);
    }

    public void SignUp()
    {
        newUser = new UserData(); // khi tạo user mới thì cho nó bộ nhớ
        // Kiểm tra trống
        if (string.IsNullOrWhiteSpace(username_Signup.text))
        {
            username_Signup.text = "Can't sign up with an empty name!";
            return;
        }
        if (string.IsNullOrWhiteSpace(password_Signup.text))
        {
            password_Signup.text = "Can't sign up with an empty password!";
            return;
        }
        newUser.Username = username_Signup.text;
        newUser.Password = password_Signup.text;
        newUser.hasPlayedTutorial = false;
        // Kiểm tra trùng lặp
        for (int i = 0; i < AccountSaveManager.instance.UserAccounts.userDatas.Count; i++)
        {
            if (newUser.Username == AccountSaveManager.instance.UserAccounts.userDatas[i].Username)
            {
                username_Signup.text = "This username has already existed!";
                return; // Kết thúc hàm, nếu không thì phần dưới sẽ được thực thi
            }
        }
        // lưu vào save manager: lưu vào cái mảng trước rồi lưu vào json
        AccountSaveManager.instance.UserAccounts.userDatas.Add(newUser);
        AccountSaveManager.instance.SaveAccounts();
        // Lưu vào playerprefs để lần sau khỏi phải đăng nhập lại
        PlayerPrefs.SetString(UserDataKey.USERNAME_KEY, newUser.Username);
        PlayerPrefs.Save();
        // Đổi tài khoản + nạp lại túi đồ, vũ khí, lịch sử đấu theo acc mới
        AccountSaveManager.instance.SetCurrentAccount(newUser);
        SceneKey.targetScene = SceneKey.MainMenu;
        SceneManager.LoadSceneAsync(SceneKey.LoadingScene);
    }

    public void LogIn()
    {
        for (int i = 0; i < AccountSaveManager.instance.UserAccounts.userDatas.Count; i++)
        {
            UserData account = AccountSaveManager.instance.UserAccounts.userDatas[i];
            if (username_Login.text == account.Username && password_Login.text == account.Password)
            {
                // Lưu vào playerprefs để lần sau khỏi phải đăng nhập lại
                PlayerPrefs.SetString(UserDataKey.USERNAME_KEY, account.Username);
                PlayerPrefs.Save();
                // Đổi tài khoản + nạp lại túi đồ, vũ khí, lịch sử đấu theo acc này
                AccountSaveManager.instance.SetCurrentAccount(account);
                SceneKey.targetScene = SceneKey.MainMenu;
                SceneManager.LoadSceneAsync(SceneKey.LoadingScene);
                return;
            }
        }
        // Khi nhập sai tên / pass
        username_Login.text = "";
        password_Login.text = "";
        Text_Wrong.SetActive(true);
    }
}