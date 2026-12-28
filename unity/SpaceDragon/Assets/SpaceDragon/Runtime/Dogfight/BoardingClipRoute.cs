namespace SpaceDragon.Dogfight
{
    public enum BoardingClipAction { Wait, Deploy, Work, Recall }

    /// <summary>Review pilot decisions only. The player must acquire the lock, deploy
    /// and resolve both returns through the regular controls and combat simulation.</summary>
    public sealed class BoardingClipRoute
    {
        public bool Recalled { get; private set; }
        public bool Complete { get; private set; }
        float outboundMetres;
        bool release;

        public BoardingClipAction Next(BoardingState member, bool locked, float targetMetres)
        {
            if (release) { release = false; return BoardingClipAction.Wait; }
            if (!member.Outside)
            {
                Complete = member.Runs == 2 && member.Dismantles == 1 && Recalled;
                if (!locked || member.Runs >= 2 || member.Runs != member.Dismantles)
                    return BoardingClipAction.Wait;
                release = true;
                return BoardingClipAction.Deploy;
            }
            if (member.Runs == 1 && member.Dismantles == 0) return BoardingClipAction.Work;
            if (member.Runs == 2 && !Recalled)
            {
                if (member.Phase == BoardingPhase.Deploying) outboundMetres = targetMetres;
                if (member.Phase == BoardingPhase.Flying && targetMetres > 0 && targetMetres <= outboundMetres * .5f)
                {
                    Recalled = release = true;
                    return BoardingClipAction.Recall;
                }
            }
            return BoardingClipAction.Wait;
        }
    }
}
