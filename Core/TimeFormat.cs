using UnityEngine;

/// <summary>
/// Час проходження у вигляді "хвилини:секунди.соті", наприклад 83.5 -> "1:23.50".
/// Рахується цілими числами, тож роздільник не залежить від мови системи.
/// </summary>
public static class TimeFormat
{
    public static string Format(float seconds)
    {
        int hundredths = Mathf.RoundToInt(seconds * 100f);
        int minutes = hundredths / 6000;
        int secs = hundredths / 100 % 60;
        return minutes + ":" + secs.ToString("00") + "." + (hundredths % 100).ToString("00");
    }
}
