using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class HandleButtons : MonoBehaviour
{
    [SerializeField]
    private string _sceneName;
    private Button _button;

    private void Awake()
    {
        _button = GetComponent<Button>();
    }

    private void OnEnable()
    {
        _button.onClick.AddListener(OnClicked);
        Debug.Log("Button enabled");
    }

    private void OnDisable()
    {
        _button.onClick.RemoveListener(OnClicked);
        Debug.Log("Button disabled");
    }

    private void OnClicked()
    {
        Time.timeScale = 0f;
        SceneManager.LoadScene(_sceneName);
        Debug.Log("Button clicked" + _sceneName);
    }
}
