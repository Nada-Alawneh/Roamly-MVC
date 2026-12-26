namespace Roamly.Web.Services.Display;

/// <summary>One colour rule for every status: what waits for the reader, what waits for someone else, what is done and what stopped.</summary>
public static class StatusTone
{
    public static string Of(string status) => "chip chip--" + status switch
    {
        "Your signature is needed" or "Ready for payment" or "Waiting for your answer" or "Your price is needed" or "Ready to become a service" or "Hotel missing" or "Not filled in yet" => "act",
        "Confirmed" or "Approved" or "Active" or "Published" or "Accepted" or "Paid" or "Settled" or "Ready" or "Recorded" or "Signed" or "In my services" => "ok",
        "Cancelled" or "Declined" or "Rejected" or "Suspended" or "Failed" or "Reversed" => "stop",
        "Draft" or "Archived" or "Inactive" or "Unpublished" or "Reservation expired" or "Expired" or "Refunded" or "Completed" or "Ended" => "off",
        _ => "wait"
    };
}
