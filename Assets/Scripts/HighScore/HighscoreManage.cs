using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class HighscoreManage : MonoBehaviour
{
    int[] highscores = new int[5];
    public TMP_Text highscoreText0; 
    public TMP_Text highscoreText1; 
    public TMP_Text highscoreText2; 
    public TMP_Text highscoreText3; 
    public TMP_Text highscoreText4; 

    void Start()
    {
        for (int i = 0; i < highscores.Length; i++)
        {
            highscores[i] = PlayerPrefs.GetInt("Highscore" + i, 0);
        }
        highscoreText0.text = "Highscore: " + highscores[0].ToString();
        highscoreText1.text = "Highscore: " + highscores[1].ToString();
        highscoreText2.text = "Highscore: " + highscores[2].ToString();
        highscoreText3.text = "Highscore: " + highscores[3].ToString();
        highscoreText4.text = "Highscore: " + highscores[4].ToString();
    }
}
