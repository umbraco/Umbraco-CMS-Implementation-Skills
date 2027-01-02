namespace MemberEval;

public interface IAccountMailSender
{
    Task SendAsync(string email, string subject, string body, CancellationToken cancellationToken);
}

public interface IHandbookDownloads
{
    IReadOnlyList<string> ForMember(int memberId);
}