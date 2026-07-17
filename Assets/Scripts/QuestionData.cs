using UnityEngine;

[System.Serializable]
public class Question
{
    public string questionText;     // โจทย์ที่จะโชว์บน UI
    public int correctAnswer;       // คำตอบที่ถูก (x)
    public int[] wrongAnswers;      // คำตอบที่ผิด (ปรับลดเหลือ 5 ข้อสำหรับเอาไปวางซ้ำ)
}

[CreateAssetMenu(fileName = "NewDifficultyBank", menuName = "Quiz/Question Bank")]
public class QuestionData : ScriptableObject
{
    [Tooltip("ใส่ค่า: easy, medium, หรือ hard (ใช้อักษรตัวเล็ก)")]
    public string difficultyName;   
    public Question[] questionList; 

    [ContextMenu("Generate 100 Equations")]
    public void GenerateQuestions()
    {
        string mode = difficultyName.Trim().ToLower();

        if (mode != "easy" && mode != "medium" && mode != "hard")
        {
            Debug.LogError("กรุณากรอก difficultyName ให้ถูกต้องก่อนกดเจนโจทย์! (ระบุเป็น: easy, medium, หรือ hard)");
            return;
        }

        questionList = new Question[100];
        
        for (int i = 0; i < 100; i++)
        {
            Question newQ = new Question();
            
            // สุ่มคำตอบจริง (x) เป็นจำนวนเต็ม
            int x = Random.Range(2, 11); 
            if (Random.Range(0, 2) == 0) x *= -1; // มีโอกาสติดลบ

            // --- สร้างโจทย์ตามระดับความยาก ---
            if (mode == "easy")
            {
                int a = Random.Range(2, 11);
                int b = Random.Range(1, 21);
                if (Random.Range(0, 2) == 0) b *= -1;

                int c = (a * x) + b;
                string op = b >= 0 ? "+" : "-";
                newQ.questionText = $"{a}x {op} {Mathf.Abs(b)} = {c}";
                newQ.correctAnswer = x;
            }
            else if (mode == "medium")
            {
                int b = Random.Range(2, 6); 
                int a = b * Random.Range(1, 5); 
                int c = Random.Range(1, 16);
                
                int d = ((a / b) * x) - c; 

                newQ.questionText = $"({a}/{b})x - {c} = {d}";
                newQ.correctAnswer = x;
            }
            else if (mode == "hard")
            {
                int a = Random.Range(2, 9); 
                int b = Random.Range(1, 16); 
                if (Random.Range(0, 2) == 0) b *= -1;

                int c = a * (x - b);
                string op = b >= 0 ? "-" : "+"; 
                newQ.questionText = $"{a}(x {op} {Mathf.Abs(b)}) = {c}";
                newQ.correctAnswer = x;
            }

            // --- เจนคำตอบที่ผิด 5 ข้อ (เอาไว้สุ่มกระจายซ้ำๆ) ---
            newQ.wrongAnswers = new int[5];
            System.Collections.Generic.HashSet<int> usedAnswers = new System.Collections.Generic.HashSet<int>();
            usedAnswers.Add(newQ.correctAnswer); // ล็อคคำตอบถูกไว้

            for (int j = 0; j < 5; j++)
            {
                int wrongX;
                do
                {
                    // สุ่มเลขหลอกรอบๆ คำตอบจริง บวกลบไม่เกิน 10
                    wrongX = newQ.correctAnswer + Random.Range(-10, 11);
                } 
                while (usedAnswers.Contains(wrongX) || wrongX == 0); // ไม่ให้ซ้ำข้ออื่น และไม่ให้เป็นเลข 0

                usedAnswers.Add(wrongX);
                newQ.wrongAnswers[j] = wrongX; // บันทึกคำตอบผิดลงอาเรย์ (ได้ทั้งหมด 5 ค่าที่ไม่ซ้ำกันเอง)
            }

            questionList[i] = newQ;
        }

        Debug.Log($"[Success] เจนโจทย์ระดับ '{mode}' 100 ข้อ พร้อมช้อยส์หลอกข้อละ 5 ค่า เรียบร้อย!");
    }
}
