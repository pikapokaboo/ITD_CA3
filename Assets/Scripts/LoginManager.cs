using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Checks the password typed into the diegetic login panel.
/// Wrong password: shows a short error message. Correct password: loads the next scene.
/// </summary>
public class LoginManager : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TMP_InputField usernameInput;
    [SerializeField] private TMP_InputField passwordInput;
    [SerializeField] private TMP_Text messageText;

    [Header("Login Settings")]
    [SerializeField] private string correctPassword = "itd2025";
    [SerializeField] private string sceneToLoad = "SampleScene";

    [Header("Feedback")]
    [SerializeField] private float errorDisplayTime = 2.5f;
    [SerializeField] private float successDelay = 0.75f;
    [SerializeField] private Color errorColor = new Color(1f, 0.35f, 0.35f);
    [SerializeField] private Color successColor = new Color(0.4f, 1f, 0.5f);

    private Coroutine hideMessageRoutine;
    private bool isLoggingIn;

    private void Start()
    {
        if (messageText != null)
            messageText.gameObject.SetActive(false);
    }

    /// <summary>Called by the 3D log in button.</summary>
    public void AttemptLogin()
    {
        if (isLoggingIn)
            return;

        string password = passwordInput != null ? passwordInput.text : string.Empty;

        if (password == correctPassword)
        {
            isLoggingIn = true;
            string user = usernameInput != null && !string.IsNullOrWhiteSpace(usernameInput.text)
                ? usernameInput.text.Trim()
                : "user";
            ShowMessage($"Welcome, {user}!", successColor, autoHide: false);
            StartCoroutine(LoadSceneAfterDelay());
        }
        else
        {
            ShowMessage("Incorrect password. Please try again.", errorColor, autoHide: true);
            if (passwordInput != null)
                passwordInput.text = string.Empty;
        }
    }

    private IEnumerator LoadSceneAfterDelay()
    {
        yield return new WaitForSeconds(successDelay);
        SceneManager.LoadScene(sceneToLoad);
    }

    private void ShowMessage(string message, Color color, bool autoHide)
    {
        if (messageText == null)
            return;

        messageText.text = message;
        messageText.color = color;
        messageText.gameObject.SetActive(true);

        if (hideMessageRoutine != null)
            StopCoroutine(hideMessageRoutine);
        if (autoHide)
            hideMessageRoutine = StartCoroutine(HideMessageAfterDelay());
    }

    private IEnumerator HideMessageAfterDelay()
    {
        yield return new WaitForSeconds(errorDisplayTime);
        messageText.gameObject.SetActive(false);
        hideMessageRoutine = null;
    }
}
