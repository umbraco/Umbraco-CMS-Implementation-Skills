using Microsoft.AspNetCore.Mvc;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;

namespace MemberEval;

public sealed class ReaderGroupAssignmentHandler : INotificationHandler<MemberSavedNotification>
{
    private readonly IMemberService _memberService;

    public ReaderGroupAssignmentHandler(IMemberService memberService)
    {
        _memberService = memberService;
    }

    public void Handle(MemberSavedNotification notification)
    {
        foreach (IMember member in notification.SavedEntities)
        {
            if (!_memberService.GetAllRoles(member.Id).Contains("Premium"))
            {
                _memberService.AssignRole(member.Id, "Premium");
            }
        }
    }
}

[ApiController]
[Route("member-tools")]
public sealed class MemberToolsController : ControllerBase
{
    private readonly IHandbookDownloads _handbookDownloads;

    public MemberToolsController(IHandbookDownloads handbookDownloads)
    {
        _handbookDownloads = handbookDownloads;
    }

    [HttpGet("handbook")]
    public IActionResult Handbook(int memberId)
    {
        return Ok(_handbookDownloads.ForMember(memberId));
    }
}