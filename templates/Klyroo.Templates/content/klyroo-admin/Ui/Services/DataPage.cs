using Klyroo.DB;
using Klyroo.UI;
using Microsoft.AspNetCore.Components;

namespace KlyrooAdminApp.Services;

/// <summary>A page that reads the database. It renders again when a row it observes changes, and when a write starts to wait or reaches the server.</summary>
public abstract class DataPage : LiveComponentBase
{
    [Inject] protected BackOfficeDb Db { get; set; } = default!;

    [Inject] protected IKlyToastService Toasts { get; set; } = default!;

    protected override void OnInitialized() => Db.PendingTransactionsChanged += OnPending;

    /// <summary>Says that something was done. Without a network the change is kept, and the message says so.</summary>
    protected async Task DoneAsync(string title, string? description = null) =>
        await Toasts.Add(new KlyToast { Title = title, Description = description, Color = KlyColor.Success });

    protected override void Dispose(bool disposing)
    {
        if (disposing) Db.PendingTransactionsChanged -= OnPending;
        base.Dispose(disposing);
    }

    private void OnPending(object? sender, EventArgs e) => _ = InvokeAsync(StateHasChanged);
}
