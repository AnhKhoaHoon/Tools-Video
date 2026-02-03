using System;
using KennDev.VideoTools.Services;
namespace KennDev.VideoTools.Core.Mediator
{
    /// <summary>
    /// Collection các Message types cho EventAggregator
    /// </summary>

    #region Log Messages

    /// <summary>
    /// Message để log ra console/status
    /// </summary>
    public record LogMessage(string Text, LogLevel Level = LogLevel.Info) : IMessage;

    public enum LogLevel
    {
        Debug,
        Info,
        Warning,
        Error,
        Success
    }

    /// <summary>
    /// Status bar update message
    /// </summary>
    public record StatusMessage(string Text, bool IsError = false) : IMessage;

    #endregion

    #region Download Messages

    /// <summary>
    /// Request download video
    /// </summary>
    public record DownloadRequestMessage(string Url, string OutputPath, DownloadOptions? Options = null) : IMessage;

    /// <summary>
    /// Download progress update
    /// </summary>
    public record DownloadProgressMessage(double Progress, string Status, int CurrentIndex = 1, int TotalCount = 1) : IMessage;

    /// <summary>
    /// Download completed
    /// </summary>
    public record DownloadCompletedMessage(string FilePath, bool Success, string? ErrorMessage = null) : IMessage;

    #endregion

    #region Video Preview Messages

    /// <summary>
    /// Request preview video
    /// </summary>
    public record VideoPreviewRequestMessage(HuntedVideo Video) : IMessage;

    /// <summary>
    /// Video selected in list
    /// </summary>
    public record VideoSelectedMessage(HuntedVideo? Video) : IMessage;

    #endregion

    #region Navigation Messages

    /// <summary>
    /// Navigate to a specific tab
    /// </summary>
    public record NavigateToTabMessage(int TabIndex) : IMessage;

    /// <summary>
    /// Open folder/file in explorer
    /// </summary>
    public record OpenInExplorerMessage(string Path, bool SelectFile = false) : IMessage;

    #endregion

    #region Settings Messages

    /// <summary>
    /// Output path changed
    /// </summary>
    public record OutputPathChangedMessage(string NewPath) : IMessage;

    #endregion
}
