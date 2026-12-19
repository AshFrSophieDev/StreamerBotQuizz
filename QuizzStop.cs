using System;

public class CPHInline
{
    public bool Execute()
    {
        // Aucune session active : aucun changement d'état
        if (!CPH.GetGlobalVar<bool>("Quizz_IsActive", false))
        {
            CPH.SendMessage("Aucun quizz en cours.");
            return true;
        }

        // Idempotent : éviter un double accusé de réception
        if (CPH.GetGlobalVar<bool>("Quizz_StopRequested", false))
        {
            return true;
        }

        // Demande d'arrêt (QuizzStart reste propriétaire de la clôture unique)
        CPH.SetGlobalVar("Quizz_StopRequested", true, false);
        CPH.SendMessage("Arrêt du quizz demandé.");
        return true;
    }
}
