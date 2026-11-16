using UnityEngine;

namespace Save
{
    public class SaveSystem : MonoBehaviour
    {
        public static void SaveScore(int score)
        {
            PlayerPrefs.SetInt("PlayerScore", score);
            PlayerPrefs.Save();
        }

        public static int LoadScore()
        {
            return PlayerPrefs.GetInt("PlayerScore", 0);
        }

        public static void MarkPickupCollected(string id)
        {
            PlayerPrefs.SetInt(id, 1);
            PlayerPrefs.Save();
        }
        
        public static bool IsPickupCollected(string key)
        {
            return PlayerPrefs.GetInt(key, 0) == 1;
        }
        
        public static void DeleteAll()
        {
            PlayerPrefs.DeleteAll();
        }
    }
}