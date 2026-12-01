[System.Serializable]
public class SaveData
{
    public const int CurrentVersion = 2;

    // ЗАВЖДИ перше поле: без нього старий сейв неможливо впізнати або мігрувати
    public int version = CurrentVersion;

    public int coins;
    public int levelIndex;
}
