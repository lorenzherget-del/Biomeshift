using UnityEngine;
using UnityEngine.UI;

public class CrosshairManager : MonoBehaviour
{
    private Image crosshairImage;

    private void Start()
    {
        crosshairImage = GetComponent<Image>();
        if (crosshairImage == null)
        {
            crosshairImage = gameObject.AddComponent<Image>();
        }

        
        if (crosshairImage.sprite == null)
        {
            Sprite aimSprite = Resources.Load<Sprite>("aim");
            if (aimSprite != null)
            {
                crosshairImage.sprite = aimSprite;
            }
            else
            {
                Debug.LogWarning("CrosshairManager: Sprite 'aim' wurde weder im Inspector gefunden noch im Resources-Ordner!");
            }
        }

        
        crosshairImage.enabled = false;
    }

    private void Update()
    {
        
        if (crosshairImage != null)
        {
            crosshairImage.enabled = Input.GetMouseButton(1);
        }
    }
}