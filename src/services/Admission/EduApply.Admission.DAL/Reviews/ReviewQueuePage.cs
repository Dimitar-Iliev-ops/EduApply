namespace EduApply.Admission.DAL.Reviews;
public sealed record ReviewQueuePage(IReadOnlyList<ReviewQueueRow> Items,long Total);
