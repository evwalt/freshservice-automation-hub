namespace Hub;

public sealed record CabItem(
    long Id,
    string Subject,
    int Risk,
    int Impact,
    DateTime? Start,
    DateTime? End,
    string Rollback,
    string Approval,
    bool Freeze);
