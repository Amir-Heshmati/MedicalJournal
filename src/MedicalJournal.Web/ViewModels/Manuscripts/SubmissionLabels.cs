using MedicalJournal.Domain.Content;

namespace MedicalJournal.Web.ViewModels.Manuscripts;

public static class SubmissionLabels
{
    public static string Label(this SubmissionStatus status) => status switch
    {
        SubmissionStatus.Received => "دریافت‌شده",
        SubmissionStatus.Assigned => "در انتظار داوری",
        SubmissionStatus.Reviewed => "در انتظار تصمیم سردبیر",
        SubmissionStatus.Accepted => "پذیرفته‌شده",
        SubmissionStatus.Rejected => "ردشده",
        SubmissionStatus.RevisionRequested => "در انتظار نسخه اصلاح‌شده",
        _ => throw new ArgumentOutOfRangeException(nameof(status))
    };

    public static string Label(this ReviewRecommendation recommendation) => recommendation switch
    {
        ReviewRecommendation.Accept => "پذیرش",
        ReviewRecommendation.Revise => "نیاز به اصلاح",
        ReviewRecommendation.Reject => "رد",
        _ => throw new ArgumentOutOfRangeException(nameof(recommendation))
    };
}
