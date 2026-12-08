using UnityEngine;
using UnityEngine.InputSystem;
using System;

// The player's running totals (money, day, customers) and the link to the save file.
// Loads the current save slot when the scene starts and saves after every customer.
public class CafeProgress : MonoBehaviour
{
    [SerializeField] private bool loadOnStart = true;
    [SerializeField] private bool autosave = true;
    [Tooltip("F5 saves, F9 loads. Handy for testing")]
    [SerializeField] private bool debugKeys = true;

    public static CafeProgress Instance { get; private set; }
    public SaveData Data { get; private set; } = new SaveData();
    public int Slot => SaveSystem.CurrentSlot;

    public event Action Changed;
    private int daycounter;
    int[] highscores = {
        PlayerPrefs.GetInt("Highscore0", 1),
        PlayerPrefs.GetInt("Highscore1", 2),
        PlayerPrefs.GetInt("Highscore2", 3),
        PlayerPrefs.GetInt("Highscore3", 4),
        PlayerPrefs.GetInt("Highscore4", 5)
    };

    int[] startScores = new int[5]; //Holds the old numbers, no need to put things in it

    private void Awake()
    {
        Instance = this;
        if (loadOnStart) Load();
        startScores = (int[])highscores.Clone(); //Clones the array so we can compare it later
    }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (!debugKeys) return;
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null) return;

        if (keyboard.f5Key.wasPressedThisFrame) Save();
        else if (keyboard.f9Key.wasPressedThisFrame) Load();
    }

    private void OnApplicationQuit()
    {
        if (autosave) WriteSave(false);
    }

    public void RecordCustomerServed(int moneyEarned)
    {
        Data.money += moneyEarned;
        Data.customersServed++;
        Changed?.Invoke();
        if (autosave) WriteSave(false);
    }

    public void RecordCustomerLost()
    {
        Data.customersLost++;
        Changed?.Invoke();
        if (autosave) WriteSave(false);
    }

    public void Recordhighscore()
    {
        Data.highscoreList = highscores;
        Changed?.Invoke(); // if it notices a change, it invokes it
        if (autosave) WriteSave(false); // if autosave is on, it saves it
    }


    // For the day/clock system to call when a day ends
    public void NextDay()
    {
        Data.day++;
        Changed?.Invoke();
        if (autosave) WriteSave(false);
        daycounter = daycounter + 1;
        for (int i = 0; i < highscores.Length; i++) //Can change the length of the highscore
        {
            if(daycounter > startScores[i])
            {
                highscores[i] = daycounter; //Sets the new highscore
                daycounter = startScores[i]; //Sets the old highscore to the new one
            }
            else
            {
                highscores[i] = startScores[i]; //Keeps the old highscore if the new one is lower
            }
            PlayerPrefs.SetInt("Highscore" + i, daycounter); //Saves the new highscore
        }
        PlayerPrefs.Save(); //This saves it
    }




    [ContextMenu("Save Now")]
    public void Save() => WriteSave(true);

    [ContextMenu("Load")]
    public void Load()
    {
        SaveData loaded = SaveSystem.Load(Slot);
        Data = loaded ?? new SaveData();
        Changed?.Invoke();
        if (loaded != null) CafeHUD.ShowMessage($"Loaded slot {Slot + 1}: day {Data.day}, ${Data.money}");
    }

    private void WriteSave(bool announce)
    {
        Data.lastSaved = DateTime.Now.ToString("yyyy-MM-dd HH:mm");
        if (SaveSystem.Save(Slot, Data) && announce) CafeHUD.ShowMessage($"Saved to slot {Slot + 1}");
    }

    [ContextMenu("Start Over (deletes this slot)")]
    public void StartOver()
    {
        SaveSystem.Delete(Slot);
        Data = new SaveData();
        Changed?.Invoke();
    }

#if UNITY_EDITOR
    [ContextMenu("Show Save Files")]
    private void ShowSaveFolder()
    {
        UnityEditor.EditorUtility.RevealInFinder(Application.persistentDataPath);
    }
#endif
}
