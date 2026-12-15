using TMPro;
using UnityEngine;

namespace DivingInBangkok
{
    public sealed class ExaminationUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel, practice, exam, retry, extras, resultArea;
        [SerializeField] private TMP_Text headline, description, dialogue, attempt, totals;
        [SerializeField, TextArea] private string welcome, ready, success, failure, mistake;

        public void Registration()
        {
            ShowPanel("CITY DRIVING TEST CENTER", "Register for guided practice, then take the practical examination.", true, false, false, true);
            dialogue.text = welcome;
        }

        public void Ready()
        {
            ShowPanel("PRACTICE REVIEW", "Start the practical examination when ready.", false, true, false, true);
            dialogue.text = ready;
        }

        public void Station(string line, string status)
        {
            panel.SetActive(false);
            dialogue.text = line;
            attempt.text = status;
        }

        public void Warn(string detail)
        {
            dialogue.text = mistake;
            attempt.text = detail;
        }

        public void Result(ExaminationScore score, int stations)
        {
            bool passed = !score.Failed && score.CompletedStations == stations;
            ShowPanel("DRIVING TEST RESULT", passed ? "PASSED  ·  Fictional in-game driving qualification only"
                : "FAILED  ·  Review the examiner feedback below.", false, false, score.RetryAllowed, true);
            resultArea.SetActive(true);
            totals.text = $"Stations: {score.CompletedStations} / {stations}    Mistakes: {score.Mistakes}    Attempt: {score.Attempts}\n"
                + $"Collisions {score.Collisions}   Parking {score.ParkingErrors}   Signals {score.SignalErrors}   Traffic {score.TrafficErrors}\n\n"
                + score.Feedback;
            dialogue.text = passed ? success : failure;
        }

        private void ShowPanel(string title, string note, bool showPractice, bool showExam, bool showRetry, bool showExtras)
        {
            panel.SetActive(true);
            headline.text = title;
            description.text = note;
            practice.SetActive(showPractice);
            exam.SetActive(showExam);
            retry.SetActive(showRetry);
            extras.SetActive(showExtras);
            resultArea.SetActive(false);
            attempt.text = "";
        }
    }
}
