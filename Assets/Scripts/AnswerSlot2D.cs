using UnityEngine;
using TMPro;

public class AnswerSlot2D : MonoBehaviour
{
    [Tooltip("Text component to show the number on the tile")]
    public TMP_Text numberText;

    [Tooltip("Optional sprite renderer to tint correct/incorrect")]
    public SpriteRenderer spriteRenderer;

    public bool IsCorrect { get; private set; }
    int myNumber;

    // Set up the slot with a value and whether it's correct
    public void SetupSlot(int value, bool isCorrect)
    {
        myNumber = value;
        IsCorrect = isCorrect;
        if (numberText != null)
            numberText.text = value.ToString();

        if (spriteRenderer != null)
        {
            spriteRenderer.color = isCorrect ? Color.green : Color.white;
        }
    }

    public int GetMyNumber()
    {
        return myNumber;
    }

    public void SetAnswer(int value, bool isCorrect)
    {
        SetupSlot(value, isCorrect);
    }

    public bool IsSlotCorrect()
    {
        return IsCorrect;
    }
}
