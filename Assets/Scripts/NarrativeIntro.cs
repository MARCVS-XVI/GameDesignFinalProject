using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[System.Serializable]
public class NarrativeBeat
{
    [TextArea(2, 5)] public string text;
    public Sprite image;
}

public class NarrativeIntro : MonoBehaviour
{
    [SerializeField] private Image backgroundImage;
    [SerializeField] private TMP_Text narrationText;
    [SerializeField] private Button nextButton;
    [SerializeField] private float charDelay = 0.04f;
    [SerializeField] private string nextSceneName = "GameScene";
    [SerializeField] private NarrativeBeat[] beats;

    private int index;
    private Coroutine typingRoutine;

    private void Awake()
    {
        nextButton.gameObject.SetActive(false);
    }

    private void Start()
    {
        nextButton.onClick.AddListener(OnNextPressed);
        ShowBeat();
    }

    private void ShowBeat()
    {
        nextButton.gameObject.SetActive(false);
        backgroundImage.sprite = beats[index].image;
        typingRoutine = StartCoroutine(TypeLine(beats[index].text));
    }

    private IEnumerator TypeLine(string line)
    {
        narrationText.text = line;
        narrationText.maxVisibleCharacters = 0;
        narrationText.ForceMeshUpdate();
        int total = narrationText.textInfo.characterCount;

        for (int i = 1; i <= total; i++)
        {
            narrationText.maxVisibleCharacters = i;
            yield return new WaitForSeconds(charDelay);
        }

        nextButton.gameObject.SetActive(true);
    }

    private void OnNextPressed()
    {
        index++;
        if (index < beats.Length) ShowBeat();
        else SceneManager.LoadScene(nextSceneName);
    }
}