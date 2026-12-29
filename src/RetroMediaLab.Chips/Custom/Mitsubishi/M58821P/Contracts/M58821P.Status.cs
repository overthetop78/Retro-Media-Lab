namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58821P.Contracts;

public readonly record struct M58821PStatus(int Score, int PreviousScore, int BallsRemaining,
    int BricksRemaining, int TargetsRemaining, int BanksCleared, bool Serving, bool Finished,
    int BallX, int BallY, int PaddleX, int PaddleWidth);
