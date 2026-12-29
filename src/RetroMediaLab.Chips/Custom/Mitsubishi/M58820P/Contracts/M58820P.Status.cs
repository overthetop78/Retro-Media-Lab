namespace RetroMediaLab.Chips.Custom.Mitsubishi.M58820P.Contracts;

public readonly record struct M58820PStatus(int LeftScore, int RightScore, int RemainingFrames,
    bool Running, bool LeftCollision, bool RightCollision);
