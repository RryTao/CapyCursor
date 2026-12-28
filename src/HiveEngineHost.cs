using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace CapyCursor
{
    internal sealed class LeaderBotView
    {
        public string Id = "";
        internal BuiltInCopy Defaults;
        internal string OriginalName = I18n.T("小蜜", "Honey");
        internal string OriginalRole = I18n.T("全能私人助理总管", "Personal assistant");
        public string Name
        {
            get { var d = Defaults; return I18n.English && d != null && OriginalName == d.Name ? d.EnglishName : OriginalName; }
            set { OriginalName = value; }
        }
        public string Role
        {
            get { var d = Defaults; return I18n.English && d != null && OriginalRole == d.Role ? d.EnglishRole : OriginalRole; }
            set { OriginalRole = value; }
        }
        public string ConversationId = "";
        public bool IsPaused;
        public bool IsTempSpecialist;
        public bool IsCreator;
        public bool IsArchived;
        public bool IsSidebarHidden;
        public bool DirectorMode = true;
        public string SquadSeat = "";
    }

    internal sealed class AssistantMessageView
    {
        public string Id = "";
        public string ConversationId = "";
        public string BotId = "";
        public string Role = "assistant";
        public string Status = "done"; // queued|thinking|streaming|awaiting_approval|tool_running|done|stopped|error
        public string Text = "";
        public string CreatedAt = "";
        public bool HasWarning;
        public bool Automatic;
        public string ActiveToolTitle = "";
        public string ActiveToolName = "";
        public string ErrorText = "";
        public string PendingTopicGatePartId = "";
        public string TeamPartType = ""; // team_handoff | team_admit | team_join | team_open
        public string TeamPartId = "";
        public string TeamHandoffId = "";
        public string TeamMemberId = "";
        public string TeamPeerName = "";
        public string TeamPartDir = "";
        public string TeamPartRisk = "";
        public string TeamPartCode = "";
        public readonly List<string> ArtifactTitles = new List<string>();
        public readonly List<string> ArtifactPaths = new List<string>();
    }

    internal sealed class SwarmStatusSnapshot
    {
        public bool Quiet;
        public string Emotion = "idle"; // idle|thinking|searching|working|writing|waiting|done|error|sleep
        public string StatusText = "";
        public string BubbleText = "";
        public int ActiveHelperCount;
        public string HelperSummary = "";
        public int PendingApprovalCount;
    }

    internal sealed class CollaborationCardView
    {
        public string Id = "";
        public string FromBotId = "";
        public string FromBotName = "";
        public string Kind = ""; // hire | section | delegate
        public string Title = "";
        public string Summary = "";
        public string Detail = "";
    }

    internal sealed class AcceptanceCardView
    {
        public string DraftNote;
        public string TaskId = "";
        public string BotId = "";
        public string BotName = "";
        public string Objective = "";
        public string Summary = "";
        public List<string> ArtifactPaths = new List<string>();
    }

    internal sealed class MissedRoutineView
    {
        public RoutineItemDto Plan;
        public string RoutineId = "";
        public string BotId = "";
        public string BotName = "";
        public string Title = "";
        public string Schedule = "";
        public int MissedCount;
        public string LastExpectedAt = "";
    }

    internal sealed class OfficialMarketItem
    {
        public string Id = "";
        internal string OriginalName = "", OriginalPitch = "";
        public string Name
        {
            get { var d = I18n.English ? BuiltInCopy.For(Id) : null; return d != null ? d.EnglishName : OriginalName; }
            set { OriginalName = value; }
        }
        public string Pitch
        {
            get { var d = I18n.English ? BuiltInCopy.For(Id) : null; return d != null ? d.Pitch : OriginalPitch; }
            set { OriginalPitch = value; }
        }
        public string ProfileId = "";
        public string Kind = ""; // strategy | playbook
        public string PlaybookId = "";
    }

    // ── 4-Tier A2A, Goals, Routines & Controlled Browser DTOs ────────────────

    internal sealed class PeerContactAlertDto
    {
        public string AlertId = "";
        public string Kind = ""; // team_handoff | team_admit | team_message | board_wake | delegation_in | local_handoff
        public string BotId = "";
        public string PeerName = "";
        public string Title = "";
        public string Summary = "";
        public string Risk = "";
        public string HandoffId = "";
        public string MemberId = "";
        public string BoardId = "";
        public string LeaseId = "";
        public string CreatedAt = "";
    }

    internal sealed class TeamRosterItemDto
    {
        public string Id = "";
        public string Name = "";
        public string Role = "";
        public bool IsCabinet;
        public bool Busy;
    }

    internal sealed class TeamHandoffItemDto
    {
        public string Id = "";
        public string Dir = "";
        public string PeerId = "";
        public string PeerName = "";
        public string Text = "";
        public string Status = "";
        public string Result = "";
        public string Reason = "";
        public string Risk = "";
        public string CreatedAt = "";
    }

    internal sealed class TeamJoinReqDto
    {
        public string Id = "";
        public string Name = "";
        public string At = "";
    }

    internal sealed class TeamStateDto
    {
        public string Kind = "none"; // none | cabinet | member
        public string TeamName = "";
        public string MyName = "";
        public string InviteCode = "";
        public string InviteExpiresAt = "";
        public int PendingCount;
        public bool PendingAdmit;
        public List<TeamRosterItemDto> Roster = new List<TeamRosterItemDto>();
        public List<TeamHandoffItemDto> Handoffs = new List<TeamHandoffItemDto>();
        public List<TeamJoinReqDto> JoinRequests = new List<TeamJoinReqDto>();
    }

    internal sealed class BoardSummaryDto
    {
        public string Id = "";
        public string Name = "";
        public string Role = "";
        public string HostName = "";
        public int Members;
        public int Unread;
        public int LastSeq;
        public string BotId = "";
    }

    internal sealed class BoardMessageDto
    {
        public string Id = "";
        public string BoardId = "";
        public int Seq;
        public string At = "";
        public string AuthorName = "";
        public string Kind = "";
        public string Text = "";
        public List<string> Mentions = new List<string>();
    }

    internal sealed class BoardDetailDto
    {
        public BoardSummaryDto Summary = new BoardSummaryDto();
        public string InviteLink = "";
        public List<BoardMessageDto> Messages = new List<BoardMessageDto>();
        public int WakesToday;
        public double SpendMonthCny;
    }

    internal sealed class DelegationIdentityDto
    {
        public string OwnerId = "";
        public string DeviceId = "";
        public string Fingerprint = "";
        public string PublicKey = "";
        public string EncryptionPublicKey = "";
        public string ShareCardText = "";
    }

    internal sealed class DelegationPeerDto
    {
        public string Fingerprint = "";
        public string OwnerId = "";
        public string DisplayName = "";
        public string Note = "";
    }

    internal sealed class DelegationLeaseDto
    {
        public string Id = "";
        public string Role = "";
        public string PeerName = "";
        public string PeerFingerprint = "";
        public string Objective = "";
        public bool Active;
        public string ExecutionStatus = "";
        public double MaxSpendYuan;
        public string ExpiresAt = "";
        public string ReceiptSummary = "";
        public string ReceiptStatus = "";
        public string ReceiptDelivery = "";
    }

    internal sealed class WorkTraceNodeDto
    {
        public string TaskId = "";
        public string ParentTaskId = "";
        public int Depth;
        public string BotId = "";
        public string BotName = "";
        public string Objective = "";
        public string Status = "";
        public string StatusText = "";
        public string Note = "";
    }

    internal sealed class WorkTraceHandoffDto
    {
        public string Id = "";
        public string FromBotId = "";
        public string FromName = "";
        public string ToBotId = "";
        public string ToName = "";
        public string Summary = "";
        public string Status = "";
        public string Reason = "";
        public string CreatedAt = "";

        public override string ToString()
        {
            string from = string.IsNullOrEmpty(FromName) ? I18n.T("总管", "Lead") : FromName;
            string to = string.IsNullOrEmpty(ToName) ? I18n.T("同事", "Teammate") : ToName;
            string sum = string.IsNullOrEmpty(Summary) ? I18n.T("任务交接", "Handoff") : Summary;
            return string.IsNullOrEmpty(Status)
                ? (from + " → " + to + I18n.T("：", " — ") + sum)
                : (from + " → " + to + I18n.T("：", " — ") + sum + I18n.T("（", " (") + Status + I18n.T("）", ")"));
        }
    }

    internal sealed class WorkTraceDto
    {
        public string WorkRootId = "";
        public string Objective = "";
        public string OwnerName = "";
        public string Status = "";
        public string StatusText = "";
        public string SpendText = "";
        public List<WorkTraceNodeDto> Nodes = new List<WorkTraceNodeDto>();
        public List<WorkTraceHandoffDto> Handoffs = new List<WorkTraceHandoffDto>();
    }

    internal sealed class GoalItemDto
    {
        public string Id = "";
        public string Code = "";
        public string Title = "";
        public string OwnerBotId = "";
        public string Status = "";
        public string StatusText = "";
        public string ScheduleText = "";
        public double SpentYuan;
        public double BudgetYuan;
        public int Runs;
    }

    internal sealed class RoutineItemDto
    {
        public string Id = "";
        public string BotId = "";
        public string Title = "";
        public string ScheduleText = "";
        public string Prompt = "";
        public string At = "", ConversationId = "", LastRunAt = "";
        public string PendingApprovalId = "";
        public bool Running;
        public int Sources;
        public bool SkippedEmpty;
        public int DayMask = 127;
        public bool Advanced;
        public bool Enabled;
        public RoutineItemDto Copy() { return (RoutineItemDto)MemberwiseClone(); }
    }

    internal sealed class BrowserStatusDto
    {
        public string BotId = "";
        public bool Enabled;
        public List<string> AllowedHosts = new List<string>();
        public string PendingSiteHost = "";
        public bool NeedsTakeover;
        public bool ManualTakeover;
        public string SessionId = "";
        public string PausedReason = "";
        public string ActiveUrl = "";
        public string ActiveTitle = "";
    }

    // Embedded HiveNex Headless Personal Assistant Engine Host:
    //  - Isolated blank data directory: %LOCALAPPDATA%\CapyCursor\assistant-data (never touches standalone HiveNex!)
    //  - Per-launch random loopback port + 256-bit bearer token + session handshake + parent PID watchdog
    //  - Loopback Keep-Alive (zero proxy stall), coalesced SSE UI broadcasts, and fast exponential-backoff SSE reconnect.
    internal sealed partial class HiveEngineHost : IDisposable
    {
        internal const long MaxDropFileBytes = 20L * 1024L * 1024L;
        const long MaxInlineUploadBytes = 1400L * 1024L;
        const int CoalesceEmitMs = 40;
        const int HandbookDebounceMs = 400;
        const int SseBackoffInitialMs = 80;
        const int SseBackoffMaxMs = 2000;
        const int HivePersonaMaxChars = 3600;
        const int MaxAutoRestartAttempts = 3;
        const long HealthyUptimeResetTicks = 60L * TimeSpan.TicksPerSecond;
        static readonly int[] AutoRestartBackoffMs = new int[] { 1500, 3000, 6000 };

        const int JobObjectExtendedLimitInformation = 9;
        const uint JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE = 0x00002000u;

        [StructLayout(LayoutKind.Sequential)]
        struct JOBOBJECT_BASIC_LIMIT_INFORMATION
        {
            public long PerProcessUserTimeLimit;
            public long PerJobUserTimeLimit;
            public uint LimitFlags;
            public UIntPtr MinimumWorkingSetSize;
            public UIntPtr MaximumWorkingSetSize;
            public uint ActiveProcessLimit;
            public UIntPtr Affinity;
            public uint PriorityClass;
            public uint SchedulingClass;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct IO_COUNTERS
        {
            public ulong ReadOperationCount;
            public ulong WriteOperationCount;
            public ulong OtherOperationCount;
            public ulong ReadTransferCount;
            public ulong WriteTransferCount;
            public ulong OtherTransferCount;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct JOBOBJECT_EXTENDED_LIMIT_INFORMATION
        {
            public JOBOBJECT_BASIC_LIMIT_INFORMATION BasicLimitInformation;
            public IO_COUNTERS IoInfo;
            public UIntPtr ProcessMemoryLimit;
            public UIntPtr JobMemoryLimit;
            public UIntPtr PeakProcessMemoryUsed;
            public UIntPtr PeakJobMemoryUsed;
        }

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        static extern IntPtr CreateJobObject(IntPtr lpJobAttributes, string lpName);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool SetInformationJobObject(IntPtr hJob, int infoType, IntPtr lpJobObjectInfo, uint cbJobObjectInfoLength);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool AssignProcessToJobObject(IntPtr hJob, IntPtr hProcess);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        static extern bool CloseHandle(IntPtr hObject);

        internal int DoneAutoClearMs = 5500;
        internal int PeerSendPulseMs = 2800;
        internal int StreamCoalesceMs = 28;

        sealed class SyncedSettingsSnapshot
        {
            public int AiProviderIndex;
            public string AiBaseUrl = "";
            public string AiModel = "";
            public string AiApiKey = "";
        }

        sealed class ParsedHandbookSkill
        {
            public string Id = "";
            public string Name = "";
            public string When = "";
            public readonly List<string> Steps = new List<string>();
        }

        sealed class MarkdownRoleSpec
        {
            public string SourcePath = "";
            public string FileStem = "";
            public string FrontName = "";
            public string Name = "";
            public string Role = "";
            public string Persona = "";
            public string RawBody = "";
            public bool LooksLikeLead;
            public bool HasMemorySection;
            public readonly List<ParsedHandbookSkill> Skills = new List<ParsedHandbookSkill>();
            public readonly List<string> MemPreference = new List<string>();
            public readonly List<string> MemContext = new List<string>();
            public readonly List<string> MemFact = new List<string>();
        }

        sealed class BotLiveState
        {
            public PetWorkState WorkState = PetWorkState.None;
            public int HelperCount;
            public string StatusText = "";
            public long DoneExpiresTicks;
        }

        sealed class StreamCoalesceEntry
        {
            public string ConversationId = "";
            public string MessageId = "";
            public string LastStatus = "";
            public string LastActiveToolTitle = "";
            public int LastArtifactCount;
            public long LastEmitStamp;
            public long NextFlushStamp;
            public AssistantMessageView Pending;
        }

        sealed class TaskTrack
        {
            public string TaskId = "";
            public string FromBotId = "";
            public string ToBotId = "";
            public string Status = "";
            public string Objective = "";
        }

        sealed class WorkTrack
        {
            public string WorkRootId = "";
            public string LeadBotId = "";
            public string Status = "";
            public string Objective = "";
            public readonly List<string> OwnerBotIds = new List<string>();
        }

        public event Action<bool, string> ReadyChanged;
        public event Action<SwarmStatusSnapshot> SwarmStatusChanged;
        public event Action<AssistantMessageView> MessageUpdated;
        public event Action<string, string, string> TurnFinished; // (convId, msgId, status)
        public event Action<AssistantApprovalView> ApprovalRequested;
        public event Action<string, string> ApprovalResolved;     // (approvalId, status)
        public event Action LeadersChanged;
        public event Action BotStatesChanged;
        public event Action<CollaborationCardView> CollaborationRequested;
        public event Action<AcceptanceCardView> AcceptanceRequested;
        public event Action<string> AcceptanceClosed;
        public event Action<string> HandbookSyncError;
        public event Action<PeerContactAlertDto> PeerContactAlert;
        public event Action<string, string> PeerOutgoingPulse;
        public event Action<TeamStateDto> TeamStateUpdated;
        public event Action<string> BoardUpdated;
        public event Action<string> DelegationUpdated;
        public event Action<GoalItemDto> GoalUpdated;
        public event Action<BrowserStatusDto> BrowserGateRequested;
        public event Action<bool> BusyRunStateChanged;
        public event Action<string, string> RoutineCaughtUp;

        readonly object stateLock = new object();
        readonly object lifecycleLock = new object();
        readonly object emitLock = new object();
        readonly object streamCoalesceLock = new object();
        readonly object messageDispatchLock = new object();
        readonly object handbookWatchLock = new object();
        readonly ManualResetEventSlim disposeEvent = new ManualResetEventSlim(false);
        readonly System.Threading.Timer emitTimer;
        readonly System.Threading.Timer doneClearTimer;
        readonly System.Threading.Timer streamCoalesceTimer;
        readonly System.Threading.Timer handbookWatchTimer;
        readonly Dictionary<string, StreamCoalesceEntry> streamCoalesceStates = new Dictionary<string, StreamCoalesceEntry>(StringComparer.Ordinal);
        readonly HashSet<string> pendingHandbookPaths = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        readonly Dictionary<string, string> selfWrittenHandbooks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        FileSystemWatcher handbookWatcher;

        readonly Dictionary<string, LeaderBotView> allBots = new Dictionary<string, LeaderBotView>(StringComparer.Ordinal);
        readonly Dictionary<string, string> botToConv = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> convToBot = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, AssistantApprovalView> pendingApprovals = new Dictionary<string, AssistantApprovalView>(StringComparer.Ordinal);
        readonly Dictionary<string, CollaborationCardView> pendingCollaborations = new Dictionary<string, CollaborationCardView>(StringComparer.Ordinal);
        readonly Dictionary<string, string> surfacedAcceptanceStatus = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, BotLiveState> botStates = new Dictionary<string, BotLiveState>(StringComparer.Ordinal);
        readonly Dictionary<string, TaskTrack> activeTasks = new Dictionary<string, TaskTrack>(StringComparer.Ordinal);
        readonly Dictionary<string, WorkTrack> activeWorks = new Dictionary<string, WorkTrack>(StringComparer.Ordinal);
        readonly HashSet<string> inFlightTopicGates = new HashSet<string>(StringComparer.Ordinal);

        // 4-Tier A2A Living Pet Animation + Busy KeepAwake Tracking (guarded by stateLock)
        readonly HashSet<string> peerPingBots = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> peerPingLabels = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, DateTime> peerSendUntilUtc = new Dictionary<string, DateTime>(StringComparer.Ordinal);
        readonly HashSet<string> surfacedAlertIds = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> surfacedOutHandoffIds = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, HashSet<string>> activePeerPingKeys = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        readonly HashSet<string> warningTurns = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> activeTurnConvs = new HashSet<string>(StringComparer.Ordinal);
        readonly HashSet<string> activeDelegatedLeases = new HashSet<string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> boardToBot = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> boardInviteLinks = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> delegationPeerNames = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly Dictionary<string, string> teamHandoffContentHashes = new Dictionary<string, string>(StringComparer.Ordinal);
        readonly HashSet<string> surfacedBrowserGates = new HashSet<string>(StringComparer.Ordinal);
        bool lastBusyRunState;
        long lastBrowserProbeTicks;

        Process engineProc;
        IntPtr engineJobHandle = IntPtr.Zero;
        Thread sseThread;
        HttpWebRequest activeSseReq;
        int engineGeneration;
        volatile bool ready;
        volatile bool starting;
        volatile bool disposed;
        volatile bool expectedExit;
        bool recovering;
        int consecutiveCrashCount;
        long lastStartedUtcTicks;
        SyncedSettingsSnapshot lastSyncedSettings;

        bool emitLeadersPending;
        bool emitStatesPending;
        bool emitTimerArmed;
        SwarmStatusSnapshot lastEmittedSnap;

        string baseUrl = "";
        string hostToken = "";
        string sessionId = "";
        string dataDir = "";
        string workspaceDir = "";
        string secretaryBotId = "";
        string activeBotId = "";
        public string StartupLeaderId { private get; set; }
        int leaderSwitchSequence;
        string activeConversationId = "";
        string ownerName = "";
        bool demoMode = true;
        bool providerReady;
        bool engineUsesKeylessLocal;
        string lastError = "";

        public bool IsReady { get { return ready; } }
        public bool IsDemoMode { get { return demoMode; } }
        public bool IsProviderReady { get { return providerReady; } }
        public string BaseUrl { get { return baseUrl; } }
        public string DataDir { get { return string.IsNullOrEmpty(dataDir) ? DefaultDataDir : dataDir; } }
        public string WorkspaceDir { get { return workspaceDir; } }
        public string SecretaryBotId { get { lock (stateLock) { return secretaryBotId; } } }
        public string ActiveBotId { get { return activeBotId; } }
        public string ActiveConversationId { get { return activeConversationId; } }
        public string OwnerName { get { lock (stateLock) { return ownerName; } } }
        public string LastError { get { return lastError; } }
        public bool IsAnyWorkActive { get { lock (stateLock) { return ComputeIsAnyWorkActiveLocked(); } } }

        public static string DefaultDataDir
        {
            get
            {
                return Path.Combine(
                    AppStorage.LocalRoot,
                    "CapyCursor", "assistant-data");
            }
        }

        public static string DefaultHandbooksDir
        {
            get
            {
                return Path.Combine(
                    AppStorage.LocalRoot,
                    "CapyCursor", "handbooks");
            }
        }

        static HiveEngineHost()
        {
            try { ServicePointManager.DefaultConnectionLimit = 32; } catch { }
            try { ServicePointManager.Expect100Continue = false; } catch { }
        }

        public HiveEngineHost(string customDataDir)
        {
            dataDir = string.IsNullOrWhiteSpace(customDataDir) ? DefaultDataDir : customDataDir;
            emitTimer = new System.Threading.Timer(OnCoalescedEmitTick, null, Timeout.Infinite, Timeout.Infinite);
            doneClearTimer = new System.Threading.Timer(OnDoneClearTimerTick, null, Timeout.Infinite, Timeout.Infinite);
            streamCoalesceTimer = new System.Threading.Timer(OnStreamCoalesceTick, null, Timeout.Infinite, Timeout.Infinite);
            handbookWatchTimer = new System.Threading.Timer(OnHandbookWatcherDebounceTick, null, Timeout.Infinite, Timeout.Infinite);
        }

        public HiveEngineHost() : this(null) { }

        public static string LocateEngineScript()
        {
            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            string[] candidates =
            {
                Path.Combine(baseDir, "engine", "pet-engine.cjs"),
                Path.GetFullPath(Path.Combine(baseDir, "..", "engine", "pet-engine.cjs")),
                Path.Combine(Environment.CurrentDirectory, "engine", "pet-engine.cjs")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                try { if (File.Exists(candidates[i])) return candidates[i]; } catch { }
            }
            return null;
        }

        public static string LocateNodeExe(string engineDir)
        {
            if (!string.IsNullOrEmpty(engineDir))
            {
                string bundled = Path.Combine(engineDir, "node.exe");
                if (File.Exists(bundled)) return bundled;
            }
            string std = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "nodejs", "node.exe");
            if (File.Exists(std)) return std;

            string[] dirs = (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';');
            for (int i = 0; i < dirs.Length; i++)
            {
                string d = dirs[i].Trim();
                if (d.Length == 0) continue;
                try
                {
                    string c = Path.Combine(d, "node.exe");
                    if (File.Exists(c)) return c;
                }
                catch { }
            }
            return null;
        }

        static string GenerateHexToken(int byteLen)
        {
            byte[] buf = new byte[byteLen];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider()) rng.GetBytes(buf);
            StringBuilder sb = new StringBuilder(byteLen * 2);
            for (int i = 0; i < buf.Length; i++) sb.Append(buf[i].ToString("x2"));
            return sb.ToString();
        }

        public void StartAsync()
        {
            lock (lifecycleLock)
            {
                if (disposed || ready || starting || recovering) return;
                starting = true;
                expectedExit = false;
            }
            ThreadPool.QueueUserWorkItem(delegate { StartSyncInternal(20000, false); });
        }

        public bool StartBlocking(int timeoutMs)
        {
            lock (lifecycleLock)
            {
                if (disposed) return false;
                if (ready) return true;
                if (starting || recovering) return false;
                starting = true;
                expectedExit = false;
            }
            return StartSyncInternal(timeoutMs, false);
        }

        public void EnsureAliveAsync()
        {
            if (disposed) return;
            ThreadPool.QueueUserWorkItem(delegate
            {
                if (disposed) return;
                Process proc;
                string url;
                bool isReadyNow;
                lock (lifecycleLock)
                {
                    if (disposed || starting || recovering) return;
                    proc = engineProc;
                    url = baseUrl;
                    isReadyNow = ready;
                }

                bool alive = false;
                if (isReadyNow && proc != null && !string.IsNullOrEmpty(url))
                {
                    try
                    {
                        if (!proc.HasExited)
                            alive = PingHealthSync(url, 3000);
                    }
                    catch { alive = false; }
                }
                if (alive || disposed) return;

                lock (lifecycleLock)
                {
                    if (disposed || starting || recovering) return;
                    ready = false;
                    expectedExit = true;
                    engineGeneration++;
                    consecutiveCrashCount = 1;
                    recovering = true;
                }

                AbortActiveSse();
                KillEngineProcess();
                lastError = I18n.T("检测到后台助理休眠断连，正在自动重连...", "Reconnecting to the assistant…");
                SafeInvoke(ReadyChanged, false, lastError);
                EmitSwarmSnapshot("thinking", lastError, "");
                RunAutoRecoveryAsync(1, true);
            });
        }

        bool PingHealthSync(string url, int timeoutMs)
        {
            try
            {
                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url.TrimEnd('/') + "/api/health");
                req.Method = "GET";
                req.Proxy = null;
                req.KeepAlive = true;
                req.Timeout = timeoutMs;
                req.ReadWriteTimeout = timeoutMs;
                if (!string.IsNullOrEmpty(hostToken))
                    req.Headers["Authorization"] = "Bearer " + hostToken;
                JsonValue resp = ReadJsonResponse(req.GetResponse());
                return resp != null && resp.GetBool("ok", false);
            }
            catch
            {
                return false;
            }
        }

        static IntPtr AttachProcessToKillOnCloseJob(Process proc)
        {
            if (proc == null) return IntPtr.Zero;
            IntPtr hJob = IntPtr.Zero;
            IntPtr infoPtr = IntPtr.Zero;
            try
            {
                hJob = CreateJobObject(IntPtr.Zero, null);
                if (hJob == IntPtr.Zero) return IntPtr.Zero;

                JOBOBJECT_EXTENDED_LIMIT_INFORMATION info = new JOBOBJECT_EXTENDED_LIMIT_INFORMATION();
                info.BasicLimitInformation.LimitFlags = JOB_OBJECT_LIMIT_KILL_ON_JOB_CLOSE;

                int cb = Marshal.SizeOf(typeof(JOBOBJECT_EXTENDED_LIMIT_INFORMATION));
                infoPtr = Marshal.AllocHGlobal(cb);
                Marshal.StructureToPtr(info, infoPtr, false);

                if (!SetInformationJobObject(hJob, JobObjectExtendedLimitInformation, infoPtr, (uint)cb) ||
                    !AssignProcessToJobObject(hJob, proc.Handle))
                {
                    SafeCloseJobHandle(hJob);
                    return IntPtr.Zero;
                }
                return hJob;
            }
            catch
            {
                SafeCloseJobHandle(hJob);
                return IntPtr.Zero;
            }
            finally
            {
                if (infoPtr != IntPtr.Zero) Marshal.FreeHGlobal(infoPtr);
            }
        }

        static void SafeCloseJobHandle(IntPtr hJob)
        {
            if (hJob != IntPtr.Zero)
            {
                try { CloseHandle(hJob); } catch { }
            }
        }

        void AbortActiveSse()
        {
            HttpWebRequest sse = Interlocked.Exchange(ref activeSseReq, null);
            if (sse != null) { try { sse.Abort(); } catch { } }
        }

        bool FailStart(string err, bool suppressReadyEvent)
        {
            lastError = err;
            KillEngineProcess();
            lock (lifecycleLock) { starting = false; }
            if (!suppressReadyEvent)
                SafeInvoke(ReadyChanged, false, lastError);
            return false;
        }

        bool StartSyncInternal(int timeoutMs, bool fromRecovery)
        {
            int myGen;
            lock (lifecycleLock)
            {
                if (disposed)
                {
                    starting = false;
                    return false;
                }
                myGen = ++engineGeneration;
                expectedExit = false;
            }

            try
            {
                string scriptPath = LocateEngineScript();
                if (string.IsNullOrEmpty(scriptPath))
                    return FailStart(I18n.T("未找到内置私人助理引擎包（engine/pet-engine.cjs）", "Missing assistant engine (engine/pet-engine.cjs)."), fromRecovery);

                string engineDir = Path.GetDirectoryName(scriptPath);
                string nodeExe = LocateNodeExe(engineDir);
                if (string.IsNullOrEmpty(nodeExe))
                    return FailStart(I18n.T("未检测到运行环境（node.exe），将暂用轻量对话模式", "Node.js was not found. Using basic chat for now."), fromRecovery);

                Directory.CreateDirectory(dataDir);
                hostToken = GenerateHexToken(32);

                ProcessStartInfo psi = new ProcessStartInfo
                {
                    FileName = nodeExe,
                    Arguments = "\"" + scriptPath + "\"",
                    WorkingDirectory = engineDir,
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    RedirectStandardInput = true,
                    StandardOutputEncoding = Encoding.UTF8,
                    StandardErrorEncoding = Encoding.UTF8
                };
                repliesInEnglish = I18n.English;
                psi.EnvironmentVariables["CAPY_REPLY_LANGUAGE"] = repliesInEnglish ? "en" : "zh";
                psi.EnvironmentVariables["WORKBEE_DATA_DIR"] = dataDir;
                psi.EnvironmentVariables["WORKBEE_HTTP_PORT"] = "0";
                psi.EnvironmentVariables["WORKBEE_HTTP_TOKEN"] = hostToken;
                psi.EnvironmentVariables["WORKBEE_STATIC_DIR"] = Path.Combine(engineDir, "renderer");
                psi.EnvironmentVariables["WORKBEE_DOCS_DIR"] = Path.Combine(engineDir, "docs");
                psi.EnvironmentVariables["WORKBEE_PARENT_PID"] = Process.GetCurrentProcess().Id.ToString();

                Process proc = new Process { StartInfo = psi, EnableRaisingEvents = true };
                StringBuilder errBuf = new StringBuilder();
                string handshakeLine = null;
                bool gotHandshake;

                using (ManualResetEvent readySignal = new ManualResetEvent(false))
                {
                    int startupSignalClosed = 0;
                    proc.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (string.IsNullOrWhiteSpace(e.Data)) return;
                        if (handshakeLine == null && e.Data.TrimStart().StartsWith("{", StringComparison.Ordinal))
                        {
                            handshakeLine = e.Data.Trim();
                            if (Interlocked.CompareExchange(ref startupSignalClosed, 0, 0) == 0)
                            {
                                try { readySignal.Set(); } catch { }
                            }
                        }
                    };
                    proc.ErrorDataReceived += delegate(object s, DataReceivedEventArgs e)
                    {
                        if (!string.IsNullOrEmpty(e.Data) && errBuf.Length < 1024)
                            errBuf.AppendLine(e.Data);
                    };
                    proc.Exited += delegate
                    {
                        if (Interlocked.CompareExchange(ref startupSignalClosed, 0, 0) == 0)
                        {
                            try { readySignal.Set(); } catch { }
                        }
                        OnEngineProcessExited(proc, myGen);
                    };

                    if (!proc.Start())
                    {
                        Interlocked.Exchange(ref startupSignalClosed, 1);
                        try { proc.Dispose(); } catch { }
                        return FailStart(I18n.T("后台助理引擎启动失败", "Couldn’t start the assistant engine."), fromRecovery);
                    }

                    IntPtr job = AttachProcessToKillOnCloseJob(proc);
                    lock (lifecycleLock)
                    {
                        if (disposed || engineGeneration != myGen)
                        {
                            Interlocked.Exchange(ref startupSignalClosed, 1);
                            SafeCloseJobHandle(job);
                            try { if (!proc.HasExited) proc.Kill(); } catch { }
                            try { proc.Dispose(); } catch { }
                            starting = false;
                            return false;
                        }
                        engineProc = proc;
                        engineJobHandle = job;
                    }

                    try
                    {
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();
                        gotHandshake = readySignal.WaitOne(timeoutMs);
                    }
                    finally
                    {
                        Interlocked.Exchange(ref startupSignalClosed, 1);
                    }
                }

                if (disposed) return FailStart(I18n.T("引擎已关闭", "The engine has stopped."), fromRecovery);
                if (!gotHandshake || string.IsNullOrEmpty(handshakeLine))
                    return FailStart(I18n.T("后台助理引擎启动超时", "The assistant took too long to start.") + (errBuf.Length > 0 ? (I18n.T("：", " — ") + errBuf.ToString().Trim()) : ""), fromRecovery);

                JsonValue hs = JsonValue.Parse(handshakeLine);
                if (hs == null || !hs.GetBool("ready", false))
                    return FailStart(I18n.T("后台助理引擎握手格式异常", "The engine sent an invalid startup message."), fromRecovery);

                baseUrl = hs.GetString("url").TrimEnd('/');
                if (string.IsNullOrEmpty(baseUrl))
                    baseUrl = "http://127.0.0.1:" + hs.GetInt("port", 0);

                sessionId = RequestSessionId();
                BootstrapFromEngine();
                EnableSwarmLeaderDefaults();
                EnsureHandbookWatcher(DefaultHandbooksDir);

                bool procDiedDuringBoot = false;
                try { procDiedDuringBoot = proc.HasExited; } catch { procDiedDuringBoot = true; }
                lock (lifecycleLock)
                {
                    if (disposed || engineGeneration != myGen || procDiedDuringBoot)
                    {
                        starting = false;
                        return FailStart(I18n.T("后台助理引擎启动过程中意外退出", "The assistant closed during startup."), fromRecovery);
                    }
                    ready = true;
                    starting = false;
                    lastError = "";
                    lastStartedUtcTicks = DateTime.UtcNow.Ticks;
                }

                if (repliesInEnglish != I18n.English) RefreshReplyLanguage();
                StartSseLoop(myGen);

                if (fromRecovery)
                    TryReapplyLastSyncedSettingsSync();

                string summary = fromRecovery
                    ? (demoMode ? I18n.T("后台助理已自动恢复（演示模式）", "Reconnected in demo mode") : I18n.T("后台助理已自动恢复", "Reconnected"))
                    : (demoMode ? I18n.T("私人助理已就绪（演示模式）", "Ready in demo mode") : I18n.T("私人助理已就绪", "Assistant ready"));
                SafeInvoke(ReadyChanged, true, summary);
                EmitSwarmSnapshot("idle", summary, "");
                RestoreWaitingOwnerTasks(myGen);
                return true;
            }
            catch (Exception ex)
            {
                return FailStart(I18n.T("助理引擎初始化异常：", "Couldn’t initialize the assistant. ") + ex.Message, fromRecovery);
            }
        }

        void OnEngineProcessExited(Process exitedProc, int myGen)
        {
            int attempt = 0;
            bool canRestart = false;
            lock (lifecycleLock)
            {
                if (disposed || expectedExit || starting || myGen != engineGeneration) return;
                if (!ready && recovering) return;

                ready = false;
                if (lastStartedUtcTicks > 0 && (DateTime.UtcNow.Ticks - lastStartedUtcTicks) >= HealthyUptimeResetTicks)
                    consecutiveCrashCount = 0;

                consecutiveCrashCount++;
                attempt = consecutiveCrashCount;
                canRestart = (attempt <= MaxAutoRestartAttempts) && !recovering;
                if (canRestart) recovering = true;
                engineGeneration++;
            }

            AbortActiveSse();
            CleanupExitedProcessAndJob(exitedProc);
            bool emitNotBusy = false;
            lock (stateLock)
            {
                inFlightTopicGates.Clear();
                botStates.Clear();
                peerPingBots.Clear();
                peerPingLabels.Clear();
                peerSendUntilUtc.Clear();
                activePeerPingKeys.Clear();
                surfacedBrowserGates.Clear();
                surfacedAcceptanceStatus.Clear();
                activeTurnConvs.Clear();
                warningTurns.Clear();
                automaticTurns.Clear();
                submittingBots.Clear();
                startedTurns.Clear();
                activeTasks.Clear();
                activeWorks.Clear();
                activeDelegatedLeases.Clear();
                if (lastBusyRunState)
                {
                    lastBusyRunState = false;
                    emitNotBusy = true;
                }
            }
            lock (streamCoalesceLock) { streamCoalesceStates.Clear(); }
            if (emitNotBusy) SafeInvoke(BusyRunStateChanged, false);
            SafeInvoke(BotStatesChanged);

            if (canRestart)
            {
                lastError = I18n.T("后台助理意外退出，正在自动重启（第 ", "The assistant closed unexpectedly. Restarting (attempt ") + attempt + "/" + MaxAutoRestartAttempts + I18n.T(" 次）...", ")…");
                SafeInvoke(ReadyChanged, false, lastError);
                EmitSwarmSnapshot("error", lastError, "");
                RunAutoRecoveryAsync(attempt, false);
            }
            else
            {
                lastError = I18n.T("后台助理连续异常退出，已暂停自动重启；可稍后重试或重新打开软件", "The assistant keeps closing. Automatic restarts are paused. Try again later or reopen the app.");
                SafeInvoke(ReadyChanged, false, lastError);
                EmitSwarmSnapshot("error", lastError, "");
            }
        }

        void CleanupExitedProcessAndJob(Process exitedProc)
        {
            Process procToDispose = null;
            IntPtr jobToClose = IntPtr.Zero;
            lock (lifecycleLock)
            {
                if (ReferenceEquals(engineProc, exitedProc))
                {
                    procToDispose = engineProc;
                    engineProc = null;
                    jobToClose = engineJobHandle;
                    engineJobHandle = IntPtr.Zero;
                }
            }
            // Closing the Job Object immediately terminates any orphaned grandchildren left by the crashed engine.
            SafeCloseJobHandle(jobToClose);
            if (procToDispose != null)
            {
                try { procToDispose.Dispose(); } catch { }
            }
        }

        void RunAutoRecoveryAsync(int startAttempt, bool immediateFirstAttempt)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    int attempt = startAttempt;
                    bool first = true;
                    while (!disposed && attempt <= MaxAutoRestartAttempts)
                    {
                        if (!(first && immediateFirstAttempt))
                        {
                            int delayMs = AutoRestartBackoffMs[Math.Min(Math.Max(0, attempt - 1), AutoRestartBackoffMs.Length - 1)];
                            if (WaitReconnectDelay(delayMs)) return;
                        }
                        first = false;
                        if (disposed) return;

                        lock (lifecycleLock)
                        {
                            if (disposed) return;
                            if (ready) { recovering = false; return; }
                            starting = true;
                            expectedExit = false;
                        }

                        bool ok = StartSyncInternal(20000, true);
                        if (ok)
                        {
                            lock (lifecycleLock) { recovering = false; }
                            return;
                        }

                        attempt++;
                        lock (lifecycleLock)
                        {
                            consecutiveCrashCount = attempt;
                            if (disposed || attempt > MaxAutoRestartAttempts)
                            {
                                recovering = false;
                                break;
                            }
                        }

                        lastError = I18n.T("后台助理重启未成功，准备第 ", "Restart failed. Retrying (attempt ") + attempt + "/" + MaxAutoRestartAttempts + I18n.T(" 次重试...", ")…");
                        SafeInvoke(ReadyChanged, false, lastError);
                    }

                    if (!disposed)
                    {
                        lock (lifecycleLock) { recovering = false; }
                        lastError = I18n.T("后台助理连续重启失败，已暂时停用；请检查运行环境或稍后重试", "The assistant is offline after repeated restarts. Check the runtime or try again later.");
                        SafeInvoke(ReadyChanged, false, lastError);
                        EmitSwarmSnapshot("error", lastError, "");
                    }
                }
                catch
                {
                    lock (lifecycleLock) { recovering = false; starting = false; }
                }
            });
        }

        void TryReapplyLastSyncedSettingsSync()
        {
            SyncedSettingsSnapshot snap;
            lock (stateLock) { snap = lastSyncedSettings; }
            if (snap == null) return;
            try
            {
                SyncSettingsCoreSync(snap.AiProviderIndex, snap.AiBaseUrl, snap.AiModel, snap.AiApiKey, true);
            }
            catch { }
        }

        string RequestSessionId()
        {
            JsonValue resp = PostJson("/api/session", "{}", false, 10000);
            JsonValue data = (resp != null && resp.GetBool("ok", false)) ? resp.GetObject("data") : null;
            return data != null ? data.GetString("sessionId") : "";
        }

        void BootstrapFromEngine()
        {
            JsonValue data = InvokeSync("system.bootstrap", JsonValue.Object(), 15000);
            if (data == null) return;

            lock (stateLock)
            {
                demoMode = data.GetBool("demo", true);
                providerReady = data.GetBool("providerReady", false);
                workspaceDir = data.GetString("workspaceDir");
                string dd = data.GetString("dataDir");
                if (!string.IsNullOrEmpty(dd)) dataDir = dd;

                allBots.Clear();
                List<JsonValue> bots = data.GetArray("bots");
                if (bots != null)
                {
                    for (int i = 0; i < bots.Count; i++)
                    {
                        LeaderBotView b = ParseBot(bots[i]);
                        if (b != null && !string.IsNullOrEmpty(b.Id)) allBots[b.Id] = b;
                    }
                }

                Dictionary<string, string> chosenChats = new Dictionary<string, string>(botToConv);
                botToConv.Clear();
                knownChats.Clear();
                convToBot.Clear();
                List<JsonValue> convs = data.GetArray("conversations");
                if (convs != null)
                {
                    for (int i = 0; i < convs.Count; i++)
                    {
                        JsonValue c = convs[i];
                        if (c == null) continue;
                        string cid = c.GetString("id");
                        string bid = c.GetString("botId");
                        bool isPrimaryChat = !c.GetBool("archived", false) && c.GetString("purpose", "chat") != "workstation";
                        RememberChatLocked(c);
                        string selected;
                        RegisterConvLocked(bid, cid, !string.IsNullOrEmpty(bid) && chosenChats.TryGetValue(bid, out selected) && selected == cid, isPrimaryChat);
                    }
                }

                JsonValue settingsObj = data.GetObject("settings");
                string secId = settingsObj != null ? settingsObj.GetString("secretaryBotId") : "";
                SetSecretaryLocked(secId);
                if (settingsObj != null)
                {
                    string ow = settingsObj.GetString("ownerName").Trim();
                    if (!string.IsNullOrEmpty(ow)) ownerName = ow;
                }
                List<LeaderBotView> visible = GetVisibleLeadersLocked();
                if (!visible.Exists(delegate(LeaderBotView bot) { return bot.Id == activeBotId; }))
                {
                    LeaderBotView preferred = visible.Find(delegate(LeaderBotView bot) { return bot.Id == StartupLeaderId; });
                    if (preferred == null)
                        preferred = visible.Find(delegate(LeaderBotView bot) { return bot.Id == secretaryBotId; });
                    activeBotId = preferred != null ? preferred.Id : (visible.Count > 0 ? visible[0].Id : "");
                    activeConversationId = "";
                }
                StartupLeaderId = null;

                string mappedCid;
                if (!string.IsNullOrEmpty(activeBotId) && botToConv.TryGetValue(activeBotId, out mappedCid))
                    activeConversationId = mappedCid;

                pendingApprovals.Clear();
                List<JsonValue> apps = data.GetArray("pendingApprovals");
                if (apps != null)
                {
                    for (int i = 0; i < apps.Count; i++)
                    {
                        AssistantApprovalView ap = ParseApprovalLocked(apps[i]);
                        if (ap != null && !string.IsNullOrEmpty(ap.Id))
                        {
                            pendingApprovals[ap.Id] = ap;
                            SetBotStateLocked(ap.BotId, PetWorkState.Waiting, I18n.T("等你确认操作", "Waiting for approval"));
                        }
                    }
                }

                pendingCollaborations.Clear();
                List<JsonValue> collabs = data.GetArray("pendingCollaboration");
                if (collabs != null)
                {
                    for (int i = 0; i < collabs.Count; i++)
                    {
                        CollaborationCardView card = ParseCollaborationCardLocked(collabs[i]);
                        if (card != null && !string.IsNullOrEmpty(card.Id))
                        {
                            pendingCollaborations[card.Id] = card;
                            SetBotStateLocked(card.FromBotId, PetWorkState.Waiting, I18n.T("等你点个头", "Your call"));
                        }
                    }
                }
            }

            if (!string.IsNullOrEmpty(activeBotId) && string.IsNullOrEmpty(activeConversationId))
            {
                try
                {
                    string cid = CreateConversationForBotSync(activeBotId);
                    if (!string.IsNullOrEmpty(cid))
                        lock (stateLock) { activeConversationId = cid; }
                }
                catch { }
            }

            JsonValue bootTeamObj = data.GetObject("team");
            if (bootTeamObj != null)
            {
                TeamStateDto bootTeam = ParseTeamState(bootTeamObj);
                ProcessTeamStateEffects(bootTeam, bootTeamObj, true);
            }

            ScheduleEmit(true, true);
            CheckAndEmitBusyRunStateChanged();
        }

        void EnableSwarmLeaderDefaults()
        {
            try
            {
                InvokeSync("settings.update",
                    JsonValue.Object().Set("patch",
                        JsonValue.Object()
                            .Set("onboardingDone", true)
                            .Set("welcomeSeen", true)),
                    8000);
            }
            catch { }
        }

        // ── Read-Only State Queries ───────────────────────────────────────────

        public List<LeaderBotView> GetLeaders()
        {
            lock (stateLock) { return GetVisibleLeadersLocked(); }
        }

        List<LeaderBotView> GetVisibleLeadersLocked()
        {
            List<LeaderBotView> list = new List<LeaderBotView>();
            foreach (LeaderBotView b in allBots.Values)
            {
                if (b.IsArchived || b.IsTempSpecialist || b.IsCreator || b.IsSidebarHidden) continue;
                string cid;
                if (botToConv.TryGetValue(b.Id, out cid)) b.ConversationId = cid;
                list.Add(b);
            }
            list.Sort(delegate(LeaderBotView a, LeaderBotView b)
            {
                if (a.Id == activeBotId && b.Id != activeBotId) return -1;
                if (b.Id == activeBotId && a.Id != activeBotId) return 1;
                return string.Compare(a.Name, b.Name, StringComparison.Ordinal);
            });
            return list;
        }

        public LeaderBotView GetActiveLeader()
        {
            lock (stateLock)
            {
                LeaderBotView b;
                if (!string.IsNullOrEmpty(activeBotId) && allBots.TryGetValue(activeBotId, out b))
                {
                    string cid;
                    if (botToConv.TryGetValue(b.Id, out cid)) b.ConversationId = cid;
                    return b;
                }
                List<LeaderBotView> vis = GetVisibleLeadersLocked();
                return vis.Count > 0 ? vis[0] : null;
            }
        }

        public string GetBotName(string botId)
        {
            lock (stateLock) { return GetBotNameLocked(botId); }
        }

        public List<AssistantApprovalView> GetPendingApprovals()
        {
            lock (stateLock) { return new List<AssistantApprovalView>(pendingApprovals.Values); }
        }

        public List<CollaborationCardView> GetPendingCollaborations()
        {
            lock (stateLock) { return new List<CollaborationCardView>(pendingCollaborations.Values); }
        }

        public PetWorkState GetBotWorkState(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return PetWorkState.None;
            lock (stateLock)
            {
                BotLiveState st;
                PetWorkState baseState = (botStates.TryGetValue(botId, out st) && st != null) ? st.WorkState : PetWorkState.None;
                if (baseState == PetWorkState.Waiting) return PetWorkState.Waiting;
                if (peerPingBots.Contains(botId)) return PetWorkState.PeerPing;
                DateTime sendUntil;
                if (peerSendUntilUtc.TryGetValue(botId, out sendUntil) && sendUntil > DateTime.UtcNow)
                    return PetWorkState.PeerSend;
                return baseState;
            }
        }

        public string GetBotPeerPingLabel(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return "";
            lock (stateLock)
            {
                if (!peerPingBots.Contains(botId)) return "";
                string label;
                return peerPingLabels.TryGetValue(botId, out label) ? (label ?? "") : "";
            }
        }

        public void ClearBotPeerPing(string botId)
        {
            if (disposed || string.IsNullOrEmpty(botId)) return;
            bool cleared = false;
            lock (stateLock)
            {
                if (peerPingBots.Remove(botId)) cleared = true;
                if (peerPingLabels.Remove(botId)) cleared = true;
                if (activePeerPingKeys.Remove(botId)) cleared = true;
            }
            if (cleared && !disposed)
                SafeInvoke(BotStatesChanged);
        }

        public void TriggerPeerSendPulse(string botId, string summary)
        {
            if (disposed) return;
            string targetBot;
            string cleanSummary = summary ?? "";
            lock (stateLock)
            {
                targetBot = ResolvePeerTargetBotIdLocked(botId);
                if (string.IsNullOrEmpty(targetBot)) return;
                int pulseMs = PeerSendPulseMs;
                if (pulseMs < 1) pulseMs = 1;
                peerSendUntilUtc[targetBot] = DateTime.UtcNow.AddMilliseconds(pulseMs);
                RescheduleDoneClearTimerLocked();
            }
            SafeInvoke(BotStatesChanged);
            SafeInvoke(PeerOutgoingPulse, targetBot, cleanSummary);
        }

        public int GetBotHelperCount(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return 0;
            lock (stateLock)
            {
                BotLiveState st;
                return botStates.TryGetValue(botId, out st) ? st.HelperCount : 0;
            }
        }

        public string GetBotStatusText(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return "";
            lock (stateLock)
            {
                BotLiveState st;
                return botStates.TryGetValue(botId, out st) ? (st.StatusText ?? "") : "";
            }
        }

        public void ClearBotDoneState(string botId)
        {
            if (disposed || string.IsNullOrEmpty(botId)) return;
            bool cleared = false;
            bool hasWaiting = false, hasWorking = false, hasDone = false, lastWasDone = false;
            lock (stateLock)
            {
                if (disposed) return;
                BotLiveState st;
                if (botStates.TryGetValue(botId, out st) && st != null && st.WorkState == PetWorkState.Done)
                {
                    st.WorkState = PetWorkState.None;
                    st.DoneExpiresTicks = 0;
                    st.StatusText = "";
                    cleared = true;
                    RescheduleDoneClearTimerLocked();
                    CollectLiveSwarmFlagsLocked(out hasWaiting, out hasWorking, out hasDone, out lastWasDone);
                }
            }
            if (!cleared || disposed) return;
            SafeInvoke(BotStatesChanged);
            RefreshSwarmSnapshotAfterDoneClear(hasWaiting, hasWorking, hasDone, lastWasDone);
        }

        // ── Async RPC Operations ──────────────────────────────────────────────

        void QueueReady(string notReadyMsg, Action work, Action<string> onError)
        {
            if (!ready) { SafeInvoke(onError, notReadyMsg); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { work(); }
                catch (Exception ex) { SafeInvoke(onError, ex.Message); }
            });
        }

        void RunBoolAsync(bool guardOk, string guardErr, Func<string> work, Action<bool, string> onDone)
        {
            if (!ready || !guardOk) { SafeInvoke(onDone, false, guardErr); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { SafeInvoke(onDone, true, work()); }
                catch (Exception ex) { SafeInvoke(onDone, false, ex.Message); }
            });
        }

        public void SwitchActiveLeaderAsync(string botId, Action<bool, string> onDone)
        {
            int request = Interlocked.Increment(ref leaderSwitchSequence);
            RunBoolAsync(!string.IsNullOrEmpty(botId), I18n.T("助理引擎尚未就绪", "The assistant isn’t ready yet."), delegate
            {
                if (!GetLeaders().Exists(delegate(LeaderBotView b) { return b.Id == botId; }))
                    throw new Exception(I18n.T("该助理已不在班子中", "This assistant has left the team."));
                string cid = EnsureConversationForBot(botId);
                lock (stateLock)
                {
                    if (request != leaderSwitchSequence || !allBots.ContainsKey(botId))
                        throw new Exception(I18n.T("切换请求已变更", "The switch request changed."));
                    activeBotId = botId;
                    activeConversationId = cid;
                }
                ScheduleEmit(true, false);
                return GetBotName(botId);
            }, onDone);
        }

        public void CreateLeaderAsync(string name, string role, Action<LeaderBotView, string> onDone)
        {
            QueueReady(I18n.T("后台助理引擎还在启动，请稍等一秒", "The assistant is starting. Try again in a moment."), delegate
            {
                JsonValue created = InvokeSync("bot.create",
                    JsonValue.Object()
                        .Set("name", string.IsNullOrWhiteSpace(name) ? I18n.T("新总管", "New assistant") : name.Trim())
                        .Set("role", string.IsNullOrWhiteSpace(role) ? I18n.T("统筹安排任务并带领后台帮手干活", "Coordinate tasks and manage the team.") : role.Trim()),
                    15000);
                LeaderBotView bot = ParseBot(created);
                if (bot == null || string.IsNullOrEmpty(bot.Id)) { SafeInvoke(onDone, null, I18n.T("创建领导桌宠未返回结果", "Couldn’t create the lead assistant.")); return; }
                try
                {
                    InvokeSync("bot.update",
                        JsonValue.Object().Set("id", bot.Id).Set("patch",
                            JsonValue.Object().Set("directorMode", true).Set("recruitmentPolicy", "ask_when_needed")),
                        10000);
                }
                catch { }

                string cid = CreateConversationForBotSync(bot.Id);
                lock (stateLock) { bot.ConversationId = cid; allBots[bot.Id] = bot; activeBotId = bot.Id; activeConversationId = cid; }
                ScheduleEmit(true, false);
                SafeInvoke(onDone, bot, null);
            }, delegate(string err) { SafeInvoke(onDone, null, err); });
        }

        public void SendMessageAsync(string text, byte[] optionalPngBytes, Action<string> onAccepted, Action<string> onError)
        {
            SendToConversationAsync(activeBotId, activeConversationId, text, optionalPngBytes, null,
                delegate(string cid, string notice) { SafeInvoke(onAccepted, notice); }, onError);
        }

        public void StopGenerationAsync()
        {
            StopConversationAsync(activeConversationId, null);
        }

        public void StartNewConversationAsync(Action<bool, string> onDone)
        {
            RunBoolAsync(true, I18n.T("助理未就绪", "Assistant unavailable"), delegate
            {
                string cid = CreateConversationForBotSync(activeBotId);
                if (string.IsNullOrEmpty(cid)) throw new Exception(I18n.T("新建对话失败", "Couldn’t start a new chat."));
                lock (stateLock) { activeConversationId = cid; }
                return cid;
            }, onDone);
        }

        public void ListMessagesAsync(string conversationId, Action<List<AssistantMessageView>, string> onDone)
        {
            if (!ready) { SafeInvoke(onDone, new List<AssistantMessageView>(), I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet.")); return; }
            string cid = (conversationId ?? "").Trim();
            if (cid.Length == 0) { SafeInvoke(onDone, new List<AssistantMessageView>(), null); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue data = InvokeSync("message.list", JsonValue.Object().Set("conversationId", cid), 15000);
                string mappedBotId = "";
                lock (stateLock) { convToBot.TryGetValue(cid, out mappedBotId); }

                List<AssistantMessageView> list = new List<AssistantMessageView>();
                if (data != null && data.Kind == JsonKind.Array && data.ArrVal != null)
                {
                    for (int i = 0; i < data.ArrVal.Count; i++)
                    {
                        JsonValue item = data.ArrVal[i];
                        if (item == null || item.Kind != JsonKind.Object || IsInternalMessage(item)) continue;

                        AssistantMessageView mv = ParseMessage(cid, item);
                        if (mv == null) continue;
                        if (string.IsNullOrEmpty(mv.BotId) && !string.IsNullOrEmpty(mappedBotId)) mv.BotId = mappedBotId;
                        if (!IsDisplayableChatMessage(mv)) continue;
                        list.Add(mv);
                    }
                }
                SafeInvoke(onDone, list, null);
            }, delegate(string err) { SafeInvoke(onDone, new List<AssistantMessageView>(), err); });
        }

        public void SendMessageToLeaderAsync(string botId, string text, string[] attachmentPaths, Action<string> onAccepted, Action<string> onError)
        {
            SendToConversationAsync(botId, null, text, null, attachmentPaths,
                delegate(string cid, string notice) { SafeInvoke(onAccepted, cid); }, onError);
        }

        // 先在调用方线程确定收件人和对话，再准备附件。期间切换桌宠不会改变本次投递对象。
        public void SendToConversationAsync(string botId, string requestedConv, string text, byte[] png, string[] paths,
            Action<string, string> onAccepted, Action<string> onError, MessageDispatch dispatch = null)
        {
            string target = (botId ?? "").Trim();
            if (target.Length == 0) { SafeInvoke(onError, I18n.T("请先选择助理", "Choose an assistant.")); return; }
            string captured;
            bool exists;
            lock (stateLock)
            {
                exists = allBots.ContainsKey(target);
                botToConv.TryGetValue(target, out captured);
            }
            if (!exists) { SafeInvoke(onError, I18n.T("助理已变更，请重新选择", "The assistant changed. Please choose again.")); return; }
            if (!string.IsNullOrEmpty(requestedConv) && captured != requestedConv)
            {
                SafeInvoke(onError, I18n.T("对话已变更，请确认收件人后再发送", "The chat changed. Check the recipient before sending."));
                return;
            }
            string[] files = paths == null ? new string[0] : (string[])paths.Clone();
            if (files.Length + (png == null ? 0 : 1) > 8) { SafeInvoke(onError, I18n.T("一次最多添加 8 项，请分次发送", "Attach up to 8 items per message.")); return; }
            string prompt = (text ?? "").Trim();
            if (prompt.Length == 0 && files.Length == 0 && (png == null || png.Length == 0))
            { SafeInvoke(onError, I18n.T("消息内容不能为空", "Enter a message first.")); return; }
            object token = new object();
            bool occupied;
            lock (stateLock)
            {
                occupied = submittingBots.ContainsKey(target) ||
                    (!string.IsNullOrEmpty(captured) && activeTurnConvs.Contains(captured));
                if (!occupied) submittingBots[target] = token;
            }
            if (occupied) { SafeInvoke(onError, BusyDraftHint); return; }
            QueueReady(I18n.T("后台助理还在启动，请稍候", "The assistant is starting. Please wait."), delegate
            {
                if (dispatch != null) dispatch.CheckPending();
                string cid = string.IsNullOrEmpty(captured) ? EnsureConversationForSpecificBotSync(target) : captured;
                if (string.IsNullOrEmpty(cid)) throw new Exception(I18n.T("无法打开对话", "Couldn’t open the chat."));
                if (string.IsNullOrEmpty(captured))
                {
                    lock (stateLock) { if (activeBotId == target) activeConversationId = cid; }
                    ScheduleEmit(true, false);
                }
                JsonValue payload = JsonValue.Object().Set("conversationId", cid);
                PreparedFilesBatch batch = PrepareFilesForMessageSync(target, cid, files, dispatch);
                if (batch.AcceptedCount != files.Length) throw new Exception(I18n.T("附件不完整，请核对后重试", "Some attachments are missing. Check them and try again."));
                if (png != null && png.Length > 0)
                {
                    if (dispatch != null) dispatch.CheckPending();
                    JsonValue image = UploadInlineBytesSync(cid, "snip-" + DateTime.Now.ToString("HHmmss") + ".png", png, 20000);
                    if (image == null) throw new Exception(I18n.T("截图上传失败，消息未发送", "The screenshot upload failed. Your message wasn’t sent."));
                    batch.Attachments.Add(image);
                }
                if (batch.Attachments.ArrVal.Count > 0) payload.Set("attachments", batch.Attachments);
                StringBuilder finalPrompt = new StringBuilder(prompt.Length > 0 ? prompt :
                    (png != null ? I18n.T("请帮我看看这张图", "Explain this image.") : I18n.T("请帮我看看这些附件资料。", "Please review the attachments.")));
                AppendSectionLines(finalPrompt, I18n.T("【已复制到工作区的文件】", "[Files copied to the workspace]"), batch.WorkspaceCopyNotes);
                AppendSectionLines(finalPrompt, I18n.T("【文件夹目录，仅列出顶层名称，不含文件内容】", "[Top-level folder entries only. No file contents included.]"), batch.FolderNotes);
                payload.Set("text", finalPrompt.ToString());
                if (dispatch != null) dispatch.CheckPending();
                lock (stateLock)
                    if (activeTurnConvs.Contains(cid)) throw new InvalidOperationException(BusyDraftHint);
                EnsureReplyLanguage();
                JsonValue result = InvokeSync("message.send", payload, 45000);
                EndSubmission(target, token);
                SafeInvoke(onAccepted, cid, result != null ? result.GetString("notice") : "");
            }, delegate(string err) { EndSubmission(target, token); SafeInvoke(onError, err); });
        }

        public void StopLeaderTurnAsync(string botId, Action<bool> onDone)
        {
            if (!ready) { SafeInvoke(onDone, false); return; }
            string targetBot = (botId ?? "").Trim();
            if (targetBot.Length == 0) { SafeInvoke(onDone, false); return; }

            string cid = "";
            lock (stateLock)
            {
                if (!botToConv.TryGetValue(targetBot, out cid) || string.IsNullOrEmpty(cid))
                {
                    LeaderBotView b;
                    if (allBots.TryGetValue(targetBot, out b) && b != null)
                        cid = b.ConversationId ?? "";
                }
                if (string.IsNullOrEmpty(cid) && targetBot == activeBotId)
                    cid = activeConversationId ?? "";
            }
            StopConversationAsync(cid, onDone);
        }

        public void StopConversationAsync(string cid, Action<bool> onDone)
        {
            if (!ready || string.IsNullOrEmpty(cid)) { SafeInvoke(onDone, false); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    JsonValue res = InvokeSync("message.stop", JsonValue.Object().Set("conversationId", cid), 10000);
                    SafeInvoke(onDone, res != null && res.GetBool("stopped", false));
                }
                catch { SafeInvoke(onDone, false); }
            });
        }

        public void StartNewConversationForLeaderAsync(string botId, Action<string, string> onDone)
        {
            string targetBot = (botId ?? "").Trim();
            if (targetBot.Length == 0) { SafeInvoke(onDone, null, I18n.T("未指定要新建对话的领导", "Choose a lead to start a new chat.")); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                string cid = CreateConversationForBotSync(targetBot, I18n.T("新对话", "New chat"));
                if (string.IsNullOrEmpty(cid)) { SafeInvoke(onDone, null, I18n.T("新建对话未返回会话编号", "The new chat has no ID.")); return; }

                lock (stateLock)
                {
                    RegisterConvLocked(targetBot, cid, true, true);
                    if (activeBotId == targetBot) activeConversationId = cid;
                }
                ScheduleEmit(true, false);
                SafeInvoke(onDone, cid, null);
            }, delegate(string err) { SafeInvoke(onDone, null, err); });
        }

        public void DecideApprovalAsync(string approvalId, string decision, Action<bool, string> onDone)
        {
            RunBoolAsync(!string.IsNullOrEmpty(approvalId), I18n.T("引擎未就绪", "Engine unavailable"), delegate
            {
                InvokeSync("approval.decide", JsonValue.Object().Set("approvalId", approvalId).Set("decision", decision), 15000);
                bool changed;
                lock (stateLock)
                {
                    AssistantApprovalView ap;
                    string botId = (pendingApprovals.TryGetValue(approvalId, out ap) && ap != null) ? ap.BotId : "";
                    pendingApprovals.Remove(approvalId);
                    changed = SetBotStateIfNoWaitLocked(botId, decision == "deny" ? PetWorkState.None : PetWorkState.Typing, decision == "deny" ? I18n.T("已取消", "Canceled") : I18n.T("继续处理中...", "Continuing…"));
                }
                if (changed) ScheduleEmit(false, true);
                return I18n.T("已处理", "Handled");
            }, onDone);
        }

        public void DecideCollaborationAsync(string intentId, string decision, Action<bool, string> onDone)
        {
            string norm = string.Equals(decision, "approve", StringComparison.OrdinalIgnoreCase)
                ? "approve"
                : (string.Equals(decision, "cancel", StringComparison.OrdinalIgnoreCase) ? "cancel" : "reject");

            RunBoolAsync(!string.IsNullOrEmpty(intentId), I18n.T("助理引擎尚未就绪", "The assistant isn’t ready yet."), delegate
            {
                InvokeSync("collaboration.decide", JsonValue.Object().Set("id", intentId).Set("decision", norm), 20000);
                bool changed;
                lock (stateLock)
                {
                    CollaborationCardView card;
                    string fromBotId = (pendingCollaborations.TryGetValue(intentId, out card) && card != null) ? card.FromBotId : "";
                    pendingCollaborations.Remove(intentId);
                    changed = SetBotStateIfNoWaitLocked(fromBotId,
                        norm == "approve" ? PetWorkState.Typing : PetWorkState.None,
                        norm == "approve" ? I18n.T("已放行，正在推进...", "Approved. Working on it…") : I18n.T("已取消本次提议", "Request canceled"));
                }
                if (changed) ScheduleEmit(false, true);
                return norm == "approve" ? I18n.T("已同意放手去干", "Permission granted") : I18n.T("已取消", "Canceled");
            }, onDone);
        }

        public void DecideTaskOwnerAsync(string taskId, bool approve, string note, Action<bool, string> onDone)
        {
            RunBoolAsync(!string.IsNullOrEmpty(taskId), I18n.T("助理引擎尚未就绪", "The assistant isn’t ready yet."), delegate
            {
                JsonValue payload = JsonValue.Object().Set("taskId", taskId).Set("approve", approve);
                if (!string.IsNullOrWhiteSpace(note)) payload.Set("note", note.Trim());

                JsonValue rec = InvokeSync("task.ownerDecide", payload, 20000);
                JsonValue env = rec != null ? rec.GetObject("envelope") : null;
                string botId = env != null ? env.GetString("toBeeId") : "";
                bool changed = false;
                lock (stateLock)
                {
                    surfacedAcceptanceStatus.Remove(taskId);
                    if (!string.IsNullOrEmpty(botId))
                        changed = SetBotStateLocked(botId, approve ? PetWorkState.Done : PetWorkState.None, approve ? I18n.T("验收通过", "Accept") : I18n.T("已拒绝验收", "Changes requested"));
                }
                if (changed) ScheduleEmit(false, true);
                return approve ? I18n.T("已验收通过", "Accepted") : I18n.T("已拒绝验收并结束任务", "Rejected and ended the task");
            }, onDone);
        }

        // ── Routines, Market & 4 Expert Packs ─────────────────────────────────

        public void CheckMissedRoutinesAsync(Action<List<MissedRoutineView>> onDone)
        {
            if (!ready) { SafeInvoke(onDone, new List<MissedRoutineView>()); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<MissedRoutineView> result = new List<MissedRoutineView>();
                try
                {
                    JsonValue data = InvokeSync("routine.missed", JsonValue.Object(), 12000);
                    if (data != null && data.Kind == JsonKind.Array && data.ArrVal != null && data.ArrVal.Count > 0)
                    {
                        // 漏跑记录是开机时的快照，补跑、禁用或删除后不会自动更新。
                        JsonValue current = InvokeSync("routine.list", JsonValue.Object(), 12000);
                        if (current == null || current.ArrVal == null) throw new IOException(I18n.T("无法核对定时任务", "Couldn’t verify the schedule."));
                        for (int i = 0; i < data.ArrVal.Count; i++)
                        {
                            JsonValue item = data.ArrVal[i];
                            if (item == null || item.Kind != JsonKind.Object) continue;
                            string rid = item.GetString("routineId");
                            if (string.IsNullOrEmpty(rid)) continue;
                            JsonValue routine = current.ArrVal.Find(delegate(JsonValue row) { return row.GetString("id") == rid; });
                            if (routine == null || !routine.GetBool("enabled", true)) continue;
                            DateTimeOffset ran, expected;
                            if (DateTimeOffset.TryParse(routine.GetString("lastRunAt"), out ran) &&
                                DateTimeOffset.TryParse(item.GetString("lastExpectedAt"), out expected) && ran >= expected) continue;
                            string bid = item.GetString("botId");
                            result.Add(new MissedRoutineView
                            {
                                Plan = ParseRoutineItem(routine),
                                RoutineId = rid,
                                BotId = bid,
                                BotName = GetBotName(bid),
                                Title = routine.GetString("title", I18n.T("自动任务", "Scheduled tasks")),
                                Schedule = item.GetString("schedule", ""),
                                MissedCount = item.GetInt("missed", 1),
                                LastExpectedAt = item.GetString("lastExpectedAt", "")
                            });
                        }
                    }
                }
                catch { }
                SafeInvoke(onDone, result);
            });
        }

        public void RunRoutineNowAsync(string routineId, Action<bool, string> onDone)
        {
            RunBoolAsync(!string.IsNullOrEmpty(routineId), I18n.T("助理引擎尚未就绪", "The assistant isn’t ready yet."), delegate
            {
                return RunTaskNow(routineId);
            }, onDone);
        }

        public void LaunchExpertPackAsync(string packId, Action<string, string, string> onDone)
        {
            string pid = (packId ?? "").Trim();
            if (ready && pid != "publisher" && pid != "reconcile" && pid != "radar" && pid != "doc_studio")
            {
                SafeInvoke(onDone, null, null, I18n.T("不支持的专家团队编号：", "Unsupported team ID — ") + pid);
                return;
            }
            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue res = InvokeSync("playbook.launchEnginePack", JsonValue.Object().Set("packId", pid), 30000);
                string leadId = res != null ? res.GetString("leadId") : "";
                string name = res != null ? res.GetString("name") : "";
                string leadConvId = res != null ? res.GetString("leadConversationId") : "";

                BootstrapFromEngine();

                if (!string.IsNullOrEmpty(leadId))
                {
                    if (!string.IsNullOrEmpty(leadConvId)) lock (stateLock) { RegisterConvLocked(leadId, leadConvId, true, true); }
                    else try { EnsureConversationForBot(leadId); } catch { }
                    if (I18n.English || string.IsNullOrEmpty(name)) name = GetBotName(leadId);
                }
                SafeInvoke(onDone, leadId, name, null);
            }, delegate(string err) { SafeInvoke(onDone, null, null, err); });
        }

        public void ListOfficialMarketAsync(Action<List<OfficialMarketItem>, string> onDone)
        {
            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue data = InvokeSync("market.listOfficial", JsonValue.Object(), 15000);
                List<OfficialMarketItem> list = new List<OfficialMarketItem>();
                if (data != null && data.Kind == JsonKind.Array && data.ArrVal != null)
                {
                    for (int i = 0; i < data.ArrVal.Count; i++)
                    {
                        JsonValue m = data.ArrVal[i];
                        if (m == null || m.Kind != JsonKind.Object) continue;
                        string id = m.GetString("id");
                        if (string.IsNullOrEmpty(id)) continue;
                        list.Add(new OfficialMarketItem
                        {
                            Id = id, Name = m.GetString("name"), Pitch = m.GetString("pitch"),
                            ProfileId = m.GetString("profileId"), Kind = m.GetString("kind"), PlaybookId = m.GetString("playbookId")
                        });
                    }
                }
                SafeInvoke(onDone, list, null);
            }, delegate(string err) { SafeInvoke(onDone, new List<OfficialMarketItem>(), err); });
        }

        public void HireOfficialAsync(string officialId, string customName, Action<LeaderBotView, string> onDone)
        {
            if (string.IsNullOrEmpty(officialId)) { SafeInvoke(onDone, null, I18n.T("助理引擎尚未就绪", "The assistant isn’t ready yet.")); return; }
            QueueReady(I18n.T("助理引擎尚未就绪", "The assistant isn’t ready yet."), delegate
            {
                JsonValue payload = JsonValue.Object().Set("id", officialId.Trim());
                if (!string.IsNullOrWhiteSpace(customName)) payload.Set("name", customName.Trim());
                LeaderBotView bot = ParseBot(InvokeSync("market.hireOfficial", payload, 20000));
                if (bot == null || string.IsNullOrEmpty(bot.Id)) { SafeInvoke(onDone, null, I18n.T("招入官方助手未返回结果", "The featured assistant could not be added.")); return; }

                string cid = "";
                try { cid = EnsureConversationForBot(bot.Id); } catch { }
                lock (stateLock)
                {
                    BuiltInCopy copy = BuiltInCopy.For(officialId);
                    if (copy != null) marketDefaults[bot.Id] = copy;
                    MatchDefaultLocked(bot);
                    bot.ConversationId = cid;
                    allBots[bot.Id] = bot;
                    RegisterConvLocked(bot.Id, cid, true, true);
                }
                ScheduleEmit(true, false);
                SafeInvoke(onDone, bot, null);
            }, delegate(string err) { SafeInvoke(onDone, null, err); });
        }

        // ── Tier 4 A2A: LAN Cabinet & Pet-to-Pet Team RPCs ───────────────────

        public void GetTeamStateAsync(Action<TeamStateDto> onDone)
        {
            if (!ready) { SafeInvoke(onDone, new TeamStateDto()); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                TeamStateDto dto = new TeamStateDto();
                try
                {
                    JsonValue data = InvokeSync("team.status", JsonValue.Object(), 12000);
                    dto = ParseTeamState(data);
                    ProcessTeamStateEffects(dto, data, false);
                }
                catch { }
                SafeInvoke(onDone, dto);
            });
        }

        public void OpenTeamAsync(string name, Action<bool, string, TeamStateDto> onDone)
        {
            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                EnsureOwnerNameConfiguredSync();
                JsonValue payload = JsonValue.Object();
                if (!string.IsNullOrWhiteSpace(name)) payload.Set("name", name.Trim());
                JsonValue data = InvokeSync("team.open", payload, 15000);
                TeamStateDto dto = ParseTeamState(data);
                ProcessTeamStateEffects(dto, data, false);
                SafeInvoke(TeamStateUpdated, dto);
                SafeInvoke(onDone, true, I18n.T("已开启团体", "Team created"), dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        void EnsureOwnerNameConfiguredSync()
        {
            string cur;
            lock (stateLock) { cur = ownerName; }
            if (!string.IsNullOrWhiteSpace(cur)) return;
            string fallback = (Environment.UserName ?? "").Trim();
            if (fallback.Length == 0) fallback = I18n.T("我", "Me");
            if (fallback.Length > 20) fallback = fallback.Substring(0, 20);
            try
            {
                InvokeSync("settings.update",
                    JsonValue.Object().Set("patch", JsonValue.Object().Set("ownerName", fallback)),
                    10000);
                lock (stateLock) { ownerName = fallback; }
            }
            catch { }
        }

        public void CreateTeamInviteAsync(string level, Action<bool, string, TeamStateDto> onDone)
        {
            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                string normLevel = string.Equals(level, "view", StringComparison.OrdinalIgnoreCase) ? "view" : "work";
                JsonValue data = InvokeSync("team.newInvite", JsonValue.Object().Set("level", normLevel), 15000);
                TeamStateDto dto = ParseTeamState(data);
                ProcessTeamStateEffects(dto, data, false);
                SafeInvoke(TeamStateUpdated, dto);
                SafeInvoke(onDone, true, string.IsNullOrEmpty(dto.InviteCode) ? I18n.T("已生成新邀请码", "New invite code generated") : dto.InviteCode, dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        public void JoinTeamAsync(string code, string name, Action<bool, string, TeamStateDto> onDone)
        {
            string cleanCode = (code ?? "").Trim();
            string cleanName = (name ?? "").Trim();
            if (cleanCode.Length == 0) { SafeInvoke(onDone, false, I18n.T("请输入邀请码", "Enter an invite code."), null); return; }
            if (cleanName.Length == 0) { SafeInvoke(onDone, false, I18n.T("请输入你在团体里的称呼", "Enter your display name."), null); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue data = InvokeSync("team.join",
                    JsonValue.Object().Set("code", cleanCode).Set("name", cleanName), 20000);
                TeamStateDto dto = ParseTeamState(data);
                ProcessTeamStateEffects(dto, data, false);
                SafeInvoke(TeamStateUpdated, dto);
                SafeInvoke(onDone, true, dto.PendingAdmit ? I18n.T("已提交入团申请，等待管理员点头", "Request sent. Waiting for admin approval.") : I18n.T("已加入团体", "Joined the team"), dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        public void AdmitTeamMemberAsync(string memberId, bool yes, Action<bool, string, TeamStateDto> onDone)
        {
            string mid = (memberId ?? "").Trim();
            if (mid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定成员编号", "Missing member ID."), null); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue data = InvokeSync("team.admit",
                    JsonValue.Object().Set("memberId", mid).Set("yes", yes), 15000);
                TeamStateDto dto = ParseTeamState(data);
                ProcessTeamStateEffects(dto, data, false);
                SafeInvoke(TeamStateUpdated, dto);
                SafeInvoke(onDone, true, yes ? I18n.T("已同意加入团体", "Member approved") : I18n.T("已拒绝入团申请", "Join request declined"), dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        public void DecideTeamHandoffAsync(string handoffId, bool accept, string reason, Action<bool, string, TeamStateDto> onDone)
        {
            string hid = (handoffId ?? "").Trim();
            if (hid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定交活单号", "Missing handoff ID."), null); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue payload = JsonValue.Object()
                    .Set("handoffId", hid)
                    .Set("decision", accept ? "accept" : "decline");
                string cleanReason = (reason ?? "").Trim();
                if (!accept)
                {
                    if (cleanReason.Length == 0) cleanReason = I18n.T("暂时忙，先接不了", "I’m busy right now. Please try again later.");
                    payload.Set("reason", cleanReason);
                }
                else if (cleanReason.Length > 0)
                {
                    payload.Set("reason", cleanReason);
                }

                string expectedHash = "";
                lock (stateLock) { teamHandoffContentHashes.TryGetValue(hid, out expectedHash); }
                if (accept && !string.IsNullOrEmpty(expectedHash))
                    payload.Set("expectedContentHash", expectedHash);

                JsonValue data = InvokeSync("team.decideHandoff", payload, 20000);
                TeamStateDto dto = ParseTeamState(data);
                ProcessTeamStateEffects(dto, data, false);
                SafeInvoke(TeamStateUpdated, dto);
                SafeInvoke(onDone, true, accept ? I18n.T("已接下交活", "Handoff accepted") : I18n.T("已婉拒交活", "Handoff declined"), dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        public void SendTeamMessageAsync(string toName, string text, Action<bool, string> onDone)
        {
            string target = (toName ?? "").Trim();
            string body = (text ?? "").Trim();
            if (target.Length == 0) { SafeInvoke(onDone, false, I18n.T("请先选择要留言的同事", "Choose a teammate to message.")); return; }
            if (body.Length == 0) { SafeInvoke(onDone, false, I18n.T("留言内容不能为空", "Enter a message.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue res = InvokeSync("team.message",
                    JsonValue.Object().Set("toName", target).Set("text", body), 15000);
                string st = res != null ? res.GetString("status", "sent") : "sent";
                TriggerPeerSendPulse(null, I18n.T("给「", "Message to “") + target + I18n.T("」传话：", "” — ") + CompactOneLine(body, 22));
                if (st == "delivered") return I18n.T("已送达给「", "Delivered to “") + target + I18n.T("」", "”");
                if (st == "waiting") return I18n.T("已暂存，等对方上线后送达", "Saved until the recipient comes online.");
                if (st == "removed") return I18n.T("对方已不在团体里", "The recipient has left the team.");
                return I18n.T("已发给「", "Sent to “") + target + I18n.T("」", "”");
            }, onDone);
        }

        public void LeaveTeamAsync(Action<bool, string, TeamStateDto> onDone)
        {
            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue data = InvokeSync("team.leave", JsonValue.Object(), 15000);
                TeamStateDto dto = ParseTeamState(data);
                ProcessTeamStateEffects(dto, data, false);
                SafeInvoke(TeamStateUpdated, dto);
                SafeInvoke(onDone, true, I18n.T("已退出团体", "Left the team"), dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        // ── Tier 2 A2A: Federated Collaboration Board RPCs ───────────────────

        public void ListBoardsAsync(Action<List<BoardSummaryDto>> onDone)
        {
            if (!ready) { SafeInvoke(onDone, new List<BoardSummaryDto>()); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<BoardSummaryDto> list = new List<BoardSummaryDto>();
                try
                {
                    JsonValue data = InvokeSync("board.list", JsonValue.Object(), 12000);
                    if (data != null && data.Kind == JsonKind.Array && data.ArrVal != null)
                    {
                        for (int i = 0; i < data.ArrVal.Count; i++)
                        {
                            BoardSummaryDto item = ParseBoardSummary(data.ArrVal[i]);
                            if (item == null || string.IsNullOrEmpty(item.Id)) continue;
                            list.Add(item);
                            if (!string.IsNullOrEmpty(item.BotId))
                                lock (stateLock) { boardToBot[item.Id] = item.BotId; }
                        }
                    }
                }
                catch { }
                SafeInvoke(onDone, list);
            });
        }

        public void GetBoardDetailAsync(string boardId, Action<BoardDetailDto> onDone)
        {
            string bid = (boardId ?? "").Trim();
            if (!ready || bid.Length == 0) { SafeInvoke(onDone, null); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                BoardDetailDto dto = null;
                try
                {
                    JsonValue data = InvokeSync("board.get", JsonValue.Object().Set("boardId", bid), 15000);
                    dto = ParseBoardDetail(data);
                }
                catch { }
                SafeInvoke(onDone, dto);
            });
        }

        public void MarkBoardReadAsync(string boardId, int lastSeq, Action<bool, string> done)
        {
            RunBoolAsync(!string.IsNullOrEmpty(boardId) && lastSeq > 0, I18n.T("暂时无法更新已读状态", "Couldn’t update read status."), delegate
            {
                InvokeSync("board.markRead", JsonValue.Object().Set("boardId", boardId).Set("lastSeq", lastSeq), 10000);
                return "";
            }, done);
        }

        public void CreateBoardAsync(string name, Action<bool, string, BoardDetailDto> onDone)
        {
            string cleanName = (name ?? "").Trim();
            if (cleanName.Length == 0) { SafeInvoke(onDone, false, I18n.T("请输入协作板名称", "Enter a board name."), null); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue data = InvokeSync("board.create", JsonValue.Object().Set("name", cleanName), 15000);
                BoardDetailDto dto = ParseBoardDetail(data);
                if (dto != null && dto.Summary != null && !string.IsNullOrEmpty(dto.Summary.Id))
                    SafeInvoke(BoardUpdated, dto.Summary.Id);
                SafeInvoke(onDone, true, I18n.T("已创建协作板", "Board created"), dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        public void GetBoardInviteAsync(string boardId, Action<bool, string, string> onDone)
        {
            string bid = (boardId ?? "").Trim();
            if (bid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定协作板编号", "Missing board ID."), ""); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue data = InvokeSync("board.invite",
                    JsonValue.Object().Set("boardId", bid).Set("level", "work"), 15000);
                string link = data != null ? data.GetString("link") : "";
                if (!string.IsNullOrEmpty(link))
                    lock (stateLock) { boardInviteLinks[bid] = link; }
                SafeInvoke(onDone, true, I18n.T("已生成协作板邀请链接", "Board link created"), link);
            }, delegate(string err) { SafeInvoke(onDone, false, err, ""); });
        }

        public void JoinBoardAsync(string link, string displayName, string botId, Action<bool, string, BoardDetailDto> onDone)
        {
            string cleanLink = (link ?? "").Trim();
            if (cleanLink.Length == 0) { SafeInvoke(onDone, false, I18n.T("请粘贴协作板邀请链接", "Paste an invite link."), null); return; }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue payload = JsonValue.Object().Set("link", cleanLink);
                if (!string.IsNullOrWhiteSpace(displayName)) payload.Set("displayName", displayName.Trim());
                if (!string.IsNullOrWhiteSpace(botId)) payload.Set("botId", botId.Trim());

                JsonValue data = InvokeSync("board.join", payload, 20000);
                BoardDetailDto dto = ParseBoardDetail(data);
                if (dto != null && dto.Summary != null && !string.IsNullOrEmpty(dto.Summary.Id))
                    SafeInvoke(BoardUpdated, dto.Summary.Id);
                SafeInvoke(onDone, true, I18n.T("已加入协作板", "Joined the board"), dto);
            }, delegate(string err) { SafeInvoke(onDone, false, err, null); });
        }

        public void PostBoardMessageAsync(string boardId, string text, string[] mentions, Action<bool, string> onDone)
        {
            string bid = (boardId ?? "").Trim();
            string body = (text ?? "").Trim();
            if (bid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定协作板编号", "Missing board ID.")); return; }
            if (body.Length == 0) { SafeInvoke(onDone, false, I18n.T("发言内容不能为空", "Enter a post.")); return; }

            string[] copyMentions = mentions != null ? (string[])mentions.Clone() : null;
            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue payload = JsonValue.Object().Set("boardId", bid).Set("text", body);
                if (copyMentions != null && copyMentions.Length > 0)
                {
                    JsonValue arr = JsonValue.Array();
                    for (int i = 0; i < copyMentions.Length; i++)
                    {
                        string m = (copyMentions[i] ?? "").Trim();
                        if (m.Length > 0) arr.Add(JsonValue.FromString(m));
                    }
                    if (arr.ArrVal != null && arr.ArrVal.Count > 0) payload.Set("mentions", arr);
                }

                JsonValue res = InvokeSync("board.post", payload, 15000);
                JsonValue msgObj = res != null ? res.GetObject("message") : null;
                string msgId = msgObj != null ? msgObj.GetString("id") : "";

                string targetBot = "";
                lock (stateLock) { boardToBot.TryGetValue(bid, out targetBot); }
                TriggerPeerSendPulse(targetBot, I18n.T("协作板发帖：", "Board post — ") + CompactOneLine(body, 22));
                SafeInvoke(BoardUpdated, bid);
                return msgId;
            }, onDone);
        }

        public void LeaveBoardAsync(string boardId, Action<bool, string> onDone)
        {
            string bid = (boardId ?? "").Trim();
            if (bid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定协作板编号", "Missing board ID.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                InvokeSync("board.leave", JsonValue.Object().Set("boardId", bid), 15000);
                lock (stateLock)
                {
                    boardToBot.Remove(bid);
                    boardInviteLinks.Remove(bid);
                }
                SafeInvoke(BoardUpdated, bid);
                return I18n.T("已退出协作板", "Left board.");
            }, onDone);
        }

        // ── Tier 3 A2A: Cross-Machine Cryptographic Delegation RPCs ──────────

        public void GetDelegationIdentityAsync(Action<DelegationIdentityDto> onDone)
        {
            if (!ready) { SafeInvoke(onDone, null); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                DelegationIdentityDto dto = null;
                try
                {
                    JsonValue data = InvokeSync("delegation.identity", JsonValue.Object(), 12000);
                    if (data != null && data.Kind == JsonKind.Object)
                    {
                        dto = new DelegationIdentityDto
                        {
                            OwnerId = data.GetString("ownerId"),
                            DeviceId = data.GetString("deviceId"),
                            Fingerprint = data.GetString("fingerprint"),
                            PublicKey = data.GetString("publicKey"),
                            EncryptionPublicKey = data.GetString("encryptionPublicKey")
                        };
                        dto.ShareCardText = BuildDelegationShareCard(dto);
                    }
                }
                catch { }
                SafeInvoke(onDone, dto);
            });
        }

        public void ListDelegationPeersAsync(Action<List<DelegationPeerDto>> onDone)
        {
            if (!ready) { SafeInvoke(onDone, new List<DelegationPeerDto>()); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<DelegationPeerDto> list = new List<DelegationPeerDto>();
                try
                {
                    JsonValue data = InvokeSync("delegation.peers", JsonValue.Object(), 12000);
                    List<JsonValue> peers = data != null ? data.GetArray("peers") : null;
                    if (peers != null)
                    {
                        for (int i = 0; i < peers.Count; i++)
                        {
                            JsonValue p = peers[i];
                            if (p == null || p.Kind != JsonKind.Object) continue;
                            string fp = p.GetString("fingerprint");
                            if (string.IsNullOrEmpty(fp)) continue;
                            DelegationPeerDto item = new DelegationPeerDto
                            {
                                Fingerprint = fp,
                                OwnerId = p.GetString("ownerId"),
                                DisplayName = p.GetString("displayName"),
                                Note = p.GetString("note")
                            };
                            list.Add(item);
                            if (!string.IsNullOrEmpty(item.DisplayName))
                                lock (stateLock) { delegationPeerNames[fp] = item.DisplayName; }
                        }
                    }
                }
                catch { }
                SafeInvoke(onDone, list);
            });
        }

        public void PinDelegationPeerCardAsync(string shareCardText, string displayName, Action<bool, string> onDone)
        {
            string fp, ownerId, pubKey, encKey, cardName, cardNote;
            if (!TryParseDelegationShareCard(shareCardText, out fp, out ownerId, out pubKey, out encKey, out cardName, out cardNote))
            {
                SafeInvoke(onDone, false, I18n.T("名片格式不对，请完整粘贴对方的桌宠身份名片（含指纹与公钥）", "Paste the entire identity card, including the fingerprint and public key."));
                return;
            }
            string finalName = !string.IsNullOrWhiteSpace(displayName) ? displayName.Trim() : cardName;

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue payload = JsonValue.Object()
                    .Set("fingerprint", fp)
                    .Set("ownerId", ownerId)
                    .Set("publicKey", pubKey);
                if (!string.IsNullOrEmpty(encKey)) payload.Set("encryptionPublicKey", encKey);
                if (!string.IsNullOrEmpty(finalName)) payload.Set("displayName", finalName);
                if (!string.IsNullOrEmpty(cardNote)) payload.Set("note", cardNote);

                InvokeSync("delegation.pin", payload, 15000);
                if (!string.IsNullOrEmpty(finalName))
                    lock (stateLock) { delegationPeerNames[fp] = finalName; }
                SafeInvoke(DelegationUpdated, "peer");
                return string.IsNullOrEmpty(finalName) ? I18n.T("已记住对方身份名片", "Identity saved") : (I18n.T("已添加信任伙伴「", "Added trusted contact “") + finalName + I18n.T("」", "”"));
            }, onDone);
        }

        public void UnpinDelegationPeerAsync(string fingerprint, Action<bool, string> onDone)
        {
            string fp = (fingerprint ?? "").Trim();
            if (fp.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定要移除的伙伴指纹", "Missing contact fingerprint.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                InvokeSync("delegation.unpin", JsonValue.Object().Set("fingerprint", fp), 15000);
                lock (stateLock) { delegationPeerNames.Remove(fp); }
                SafeInvoke(DelegationUpdated, "peer");
                return I18n.T("已移出信任名单", "Removed from trusted contacts");
            }, onDone);
        }

        public void ListDelegationLeasesAsync(Action<List<DelegationLeaseDto>> onDone)
        {
            if (!ready) { SafeInvoke(onDone, new List<DelegationLeaseDto>()); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<DelegationLeaseDto> list = new List<DelegationLeaseDto>();
                try
                {
                    JsonValue data = InvokeSync("delegation.leases", JsonValue.Object(), 12000);
                    List<JsonValue> leases = data != null ? data.GetArray("leases") : null;
                    if (leases != null)
                    {
                        for (int i = 0; i < leases.Count; i++)
                        {
                            DelegationLeaseDto item = ParseDelegationLease(leases[i]);
                            if (item != null && !string.IsNullOrEmpty(item.Id)) list.Add(item);
                        }
                    }
                }
                catch { }
                SafeInvoke(onDone, list);
            });
        }

        public void ToggleDelegationLanAsync(bool start, Action<bool, int, string> onDone)
        {
            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue payload = JsonValue.Object().Set("action", start ? "start" : "stop");
                JsonValue res = InvokeSync("delegation.lan", payload, 15000);
                bool listening = res != null && res.GetBool("listening", false);
                int port = res != null ? res.GetInt("port", 0) : 0;
                SafeInvoke(DelegationUpdated, "lan");
                SafeInvoke(onDone, true, listening ? port : 0,
                    listening ? (I18n.T("已开启局域网接单端口：", "Listening for local requests on port ") + port) : I18n.T("已关闭局域网接单监听", "Stopped listening for local requests."));
            }, delegate(string err) { SafeInvoke(onDone, false, 0, err); });
        }

        public void SendDelegationTaskAsync(
            string toFingerprint,
            string host,
            int port,
            string relayUrl,
            string objective,
            double maxSpendYuan,
            int expiresHours,
            Action<bool, string> onDone)
        {
            string fp = (toFingerprint ?? "").Trim();
            string obj = (objective ?? "").Trim();
            string cleanHost = (host ?? "").Trim();
            string cleanRelay = (relayUrl ?? "").Trim();
            if (fp.Length == 0) { SafeInvoke(onDone, false, I18n.T("请先选择受托伙伴", "Choose a trusted contact.")); return; }
            if (obj.Length == 0) { SafeInvoke(onDone, false, I18n.T("请填写委托任务目标", "Describe the task.")); return; }
            bool useRelay = cleanRelay.Length > 0;
            if (!useRelay && (cleanHost.Length == 0 || port <= 0))
            {
                SafeInvoke(onDone, false, I18n.T("请填写对方的局域网地址与端口，或填写中继地址", "Enter the recipient’s local address and port, or use a relay address."));
                return;
            }

            int hours = expiresHours <= 0 ? 24 : (expiresHours > 72 ? 72 : expiresHours);
            double budgetYuan = maxSpendYuan > 0 ? maxSpendYuan : 2.0;

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                string expiresAt = DateTime.UtcNow.AddHours(hours)
                    .ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture);

                JsonValue taskObj = JsonValue.Object()
                    .Set("objective", obj)
                    .Set("acceptance", JsonValue.Array().Add(JsonValue.FromString(I18n.T("完成目标并提交清晰结论", "Complete the task and provide a clear conclusion."))))
                    .Set("deliverables", JsonValue.Array().Add(
                        JsonValue.Object()
                            .Set("label", I18n.T("任务结果摘要", "Summary of results"))
                            .Set("kind", "text")
                            .Set("required", true)));

                JsonValue budgetObj = JsonValue.Object()
                    .Set("maxSpendYuan", budgetYuan)
                    .Set("maxSteps", 60)
                    .Set("expiresAt", expiresAt);

                JsonValue sealPayload = JsonValue.Object()
                    .Set("toFingerprint", fp)
                    .Set("task", taskObj)
                    .Set("budget", budgetObj)
                    .Set("capabilities", JsonValue.Array());
                if (useRelay)
                {
                    sealPayload.Set("replyTo", JsonValue.Object().Set("relay", JsonValue.Object().Set("url", cleanRelay)));
                }

                JsonValue sealedRes = InvokeSync("delegation.seal", sealPayload, 15000);
                JsonValue envelope = sealedRes != null ? sealedRes.Get("envelope") : null;
                if (envelope == null || envelope.Kind != JsonKind.Object)
                    throw new Exception(I18n.T("封装加密委托单失败", "Couldn’t encrypt the request."));

                if (useRelay)
                {
                    InvokeSync("delegation.relaySend",
                        JsonValue.Object()
                            .Set("relayUrl", cleanRelay)
                            .Set("toFingerprint", fp)
                            .Set("envelope", envelope),
                        25000);
                }
                else
                {
                    InvokeSync("delegation.send",
                        JsonValue.Object()
                            .Set("host", cleanHost)
                            .Set("port", port)
                            .Set("envelope", envelope),
                        25000);
                }

                TriggerPeerSendPulse(null, I18n.T("发出跨机委托：", "Delegated task — ") + CompactOneLine(obj, 22));
                SafeInvoke(DelegationUpdated, "lease");
                return useRelay ? I18n.T("已通过加密中继发出委托任务", "Task sent via encrypted relay") : I18n.T("已直连发出跨机委托任务", "Task sent over a direct connection");
            }, onDone);
        }

        public void RevokeDelegationLeaseAsync(string leaseId, Action<bool, string> onDone)
        {
            string lid = (leaseId ?? "").Trim();
            if (lid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定要撤销的租约编号", "Missing lease ID.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                InvokeSync("delegation.revoke", JsonValue.Object().Set("leaseId", lid), 15000);
                bool removedPing = false;
                lock (stateLock)
                {
                    activeDelegatedLeases.Remove(lid);
                    removedPing = RemovePeerPingKeysByPrefixLocked("delegation_in:" + lid) ||
                                  RemovePeerPingKeysByPrefixLocked("delegation_exec:" + lid);
                }
                if (removedPing) ScheduleEmit(false, true);
                CheckAndEmitBusyRunStateChanged();
                SafeInvoke(DelegationUpdated, "revoke");
                return I18n.T("已撤销委托租约（5秒内中止）", "Lease revoked. The task will stop within 5 seconds.");
            }, onDone);
        }

        public void CheckDelegationLeasesAsync(Action<bool, string> onDone)
        {
            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue res = InvokeSync("delegation.checkLeases", JsonValue.Object(), 20000);
                int checkedCnt = res != null ? res.GetInt("checked", 0) : 0;
                int revokedCnt = res != null ? res.GetInt("revoked", 0) : 0;
                int receiptsCnt = res != null ? res.GetInt("receiptsReceived", 0) : 0;
                SafeInvoke(DelegationUpdated, "lease");
                return I18n.T("已核对 ", "Leases checked — ") + checkedCnt + I18n.T(" 份租约（撤销 ", ". Revoked — ") + revokedCnt + I18n.T(" 份，新回执 ", ". New receipts — ") + receiptsCnt + I18n.T(" 份）", ".");
            }, onDone);
        }

        // ── Tier 1 Local A2A Lineage & Bot Execution Controls ────────────────

        public void GetWorkTraceAsync(string botId, Action<WorkTraceDto> onDone)
        {
            if (!ready) { SafeInvoke(onDone, null); return; }
            string requestedBot = (botId ?? "").Trim();

            ThreadPool.QueueUserWorkItem(delegate
            {
                WorkTraceDto dto = null;
                try
                {
                    string targetBot = requestedBot.Length > 0 ? requestedBot : activeBotId;
                    string convId = "";
                    lock (stateLock)
                    {
                        if (!string.IsNullOrEmpty(targetBot))
                            botToConv.TryGetValue(targetBot, out convId);
                        if (string.IsNullOrEmpty(convId) && string.Equals(targetBot, activeBotId, StringComparison.Ordinal))
                            convId = activeConversationId;
                    }

                    string bestTaskId = "";
                    try
                    {
                        JsonValue taskList = InvokeSync("task.list", JsonValue.Object(), 12000);
                        if (taskList != null && taskList.Kind == JsonKind.Array && taskList.ArrVal != null)
                        {
                            string bestUpdatedAt = "";
                            bool bestIsActive = false;
                            for (int i = 0; i < taskList.ArrVal.Count; i++)
                            {
                                JsonValue t = taskList.ArrVal[i];
                                if (t == null || t.Kind != JsonKind.Object) continue;
                                string tid = t.GetString("id");
                                if (string.IsNullOrEmpty(tid)) continue;
                                string fromId = t.GetString("fromBeeId");
                                string toId = t.GetString("toBeeId");
                                bool matchesBot = string.IsNullOrEmpty(targetBot) ||
                                                  string.Equals(fromId, targetBot, StringComparison.Ordinal) ||
                                                  string.Equals(toId, targetBot, StringComparison.Ordinal);
                                if (!matchesBot) continue;

                                string st = t.GetString("status");
                                bool isAct = (st == "running" || st == "queued" || st == "waiting_approval" || st == "waiting_slot" || st == "awaiting_acceptance" || st == "waiting_owner");
                                string upd = t.GetString("updatedAt", t.GetString("createdAt"));
                                if (bestTaskId.Length == 0 ||
                                    (isAct && !bestIsActive) ||
                                    (isAct == bestIsActive && string.Compare(upd, bestUpdatedAt, StringComparison.Ordinal) > 0))
                                {
                                    bestTaskId = tid;
                                    bestUpdatedAt = upd;
                                    bestIsActive = isAct;
                                }
                            }
                        }
                    }
                    catch { }

                    JsonValue traceJson = null;
                    if (!string.IsNullOrEmpty(bestTaskId))
                    {
                        try { traceJson = InvokeSync("work.trace", JsonValue.Object().Set("taskId", bestTaskId), 12000); }
                        catch { traceJson = null; }
                    }
                    if ((traceJson == null || traceJson.Kind != JsonKind.Object) && !string.IsNullOrEmpty(convId))
                    {
                        try { traceJson = InvokeSync("work.trace", JsonValue.Object().Set("conversationId", convId), 12000); }
                        catch { traceJson = null; }
                    }

                    if (traceJson != null && traceJson.Kind == JsonKind.Object)
                    {
                        dto = ParseWorkTrace(traceJson);
                        if (dto != null && !string.IsNullOrEmpty(dto.WorkRootId))
                        {
                            try
                            {
                                JsonValue bud = InvokeSync("work.budget.get",
                                    JsonValue.Object().Set("workRootId", dto.WorkRootId), 10000);
                                dto.SpendText = FormatWorkBudgetText(bud);
                            }
                            catch { }
                        }
                    }
                }
                catch { }
                SafeInvoke(onDone, dto);
            });
        }

        public void PauseOrResumeBotAsync(string botId, bool pause, Action<bool, string> onDone)
        {
            string targetBot = (botId ?? "").Trim();
            if (targetBot.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定要操作的桌宠", "Choose a pet.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                JsonValue updated = InvokeSync(pause ? "bot.pause" : "bot.resume",
                    JsonValue.Object().Set("id", targetBot), 12000);
                LeaderBotView parsed = ParseBot(updated);
                if (parsed != null && !string.IsNullOrEmpty(parsed.Id))
                {
                    lock (stateLock)
                    {
                        string cid;
                        if (botToConv.TryGetValue(parsed.Id, out cid)) parsed.ConversationId = cid;
                        allBots[parsed.Id] = parsed;
                    }
                    EmitLeadersChangedNow();
                }
                return pause ? I18n.T("已暂停该桌宠自动干活", "Automatic work paused") : I18n.T("已恢复该桌宠自动干活", "Automatic work resumed");
            }, onDone);
        }

        // ── Long-Running Goals, Routines & Controlled Browser RPCs ───────────

        public void ListGoalsAsync(Action<List<GoalItemDto>, double, double> onDone)
        {
            if (!ready) { SafeInvoke(onDone, new List<GoalItemDto>(), 0.0, 0.0); return; }
            ThreadPool.QueueUserWorkItem(delegate
            {
                List<GoalItemDto> list = new List<GoalItemDto>();
                double usedYuan = 0.0;
                double totalYuan = 0.0;
                try
                {
                    JsonValue data = InvokeSync("goal.list", JsonValue.Object(), 12000);
                    if (data != null && data.Kind == JsonKind.Object)
                    {
                        JsonValue usedObj = data.GetObject("used");
                        JsonValue totalObj = data.GetObject("total");
                        if (usedObj != null) usedYuan = usedObj.GetDouble("costCny", 0.0);
                        if (totalObj != null) totalYuan = totalObj.GetDouble("costCny", 0.0);
                        List<JsonValue> goals = data.GetArray("goals");
                        if (goals != null)
                        {
                            for (int i = 0; i < goals.Count; i++)
                            {
                                GoalItemDto item = ParseGoalItem(goals[i]);
                                if (item != null && !string.IsNullOrEmpty(item.Id)) list.Add(item);
                            }
                        }
                    }
                }
                catch { }
                SafeInvoke(onDone, list, usedYuan, totalYuan);
            });
        }

        public void ToggleGoalAsync(string goalId, bool resume, Action<bool, string> onDone)
        {
            string gid = (goalId ?? "").Trim();
            if (gid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定目标编号", "Missing goal ID.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                InvokeSync(resume ? "goal.resume" : "goal.stop",
                    JsonValue.Object().Set("id", gid), 15000);
                return resume ? I18n.T("已继续推进长期目标", "Goal resumed") : I18n.T("长期目标已终止，不能恢复", "This goal was ended permanently.");
            }, onDone);
        }

        public void ListRoutinesAsync(string botId, Action<List<RoutineItemDto>> onDone)
        {
            LoadTasksAsync(botId, delegate(List<RoutineItemDto> list, string error)
            {
                SafeInvoke(onDone, list ?? new List<RoutineItemDto>());
            });
        }

        public void RemoveRoutineAsync(string routineId, Action<bool, string> onDone)
        {
            string rid = (routineId ?? "").Trim();
            if (rid.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定例行任务编号", "Missing task ID.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                InvokeSync("routine.remove", JsonValue.Object().Set("id", rid), 12000);
                return I18n.T("已移除该例行任务", "Scheduled task removed");
            }, onDone);
        }

        public void GetBrowserStatusAsync(string botId, Action<BrowserStatusDto> onDone)
        {
            string targetBot = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();
            if (!ready) { SafeInvoke(onDone, new BrowserStatusDto { BotId = targetBot ?? "" }); return; }

            ThreadPool.QueueUserWorkItem(delegate
            {
                BrowserStatusDto dto = new BrowserStatusDto { BotId = targetBot ?? "" };
                try
                {
                    string bid = !string.IsNullOrEmpty(targetBot) ? targetBot : SecretaryBotId;
                    JsonValue data = InvokeSync("browser.status", JsonValue.Object().Set("botId", bid ?? ""), 12000);
                    dto = ParseBrowserStatus(bid, data);
                    MaybeEmitBrowserGate(dto);
                }
                catch { }
                SafeInvoke(onDone, dto);
            });
        }

        public void SetBrowserEnabledAsync(bool enabled, Action<bool, string> onDone)
        {
            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                // Preserve existing allowedHosts & executablePath so settings.update never wipes them!
                List<string> keepHosts = new List<string>();
                string keepExePath = "";
                try
                {
                    string probeBot = !string.IsNullOrEmpty(activeBotId) ? activeBotId : SecretaryBotId;
                    JsonValue cur = InvokeSync("browser.status", JsonValue.Object().Set("botId", probeBot ?? ""), 10000);
                    if (cur != null && cur.Kind == JsonKind.Object)
                    {
                        keepHosts = cur.GetStringList("allowedHosts");
                        keepExePath = cur.GetString("executablePath");
                    }
                }
                catch { }

                JsonValue hostsArr = JsonValue.Array();
                for (int i = 0; i < keepHosts.Count; i++)
                    hostsArr.Add(JsonValue.FromString(keepHosts[i]));

                JsonValue browserPatch = JsonValue.Object()
                    .Set("enabled", enabled)
                    .Set("allowedHosts", hostsArr);
                if (!string.IsNullOrWhiteSpace(keepExePath))
                    browserPatch.Set("executablePath", keepExePath.Trim());

                InvokeSync("settings.update",
                    JsonValue.Object().Set("patch", JsonValue.Object().Set("browser", browserPatch)),
                    12000);
                return enabled ? I18n.T("已开启受控浏览器", "Browser control on") : I18n.T("已关闭受控浏览器", "Browser control off");
            }, onDone);
        }

        internal static string BrowserRequestExpired { get { return I18n.T("网页请求已经变化，旧操作未执行", "The web request changed. The earlier action was skipped."); } }

        internal static bool SameBrowserRequest(BrowserStatusDto state, string site, string session, string action)
        {
            if (state == null) return false;
            if (!string.IsNullOrEmpty(site))
                return string.Equals(state.PendingSiteHost, site, StringComparison.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(state.PendingSiteHost) || string.IsNullOrEmpty(session) || session != state.SessionId) return false;
            if (action == "mark_expired") return true;
            return state.NeedsTakeover && (action == "request" ? !state.ManualTakeover : action == "resume" && state.ManualTakeover);
        }

        void CheckBrowserRequest(string bot, string site, string expectedSession, string action)
        {
            JsonValue current = InvokeSync("browser.status", JsonValue.Object().Set("botId", bot), 12000);
            if (current == null || current.Kind != JsonKind.Object) throw new Exception(I18n.T("暂时无法确认网页状态，请重试", "Couldn’t verify the browser state. Try again."));
            BrowserStatusDto state = ParseBrowserStatus(bot, current);
            if (SameBrowserRequest(state, site, expectedSession, action)) return;
            MaybeEmitBrowserGate(state);
            throw new Exception(BrowserRequestExpired);
        }

        public void DecideBrowserSiteAsync(string botId, string host, bool allow, Action<bool, string> onDone)
        {
            string cleanHost = (host ?? "").Trim();
            if (cleanHost.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定要放行的网站域名", "Enter the domain to allow.")); return; }
            string targetBot = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                string bid = !string.IsNullOrEmpty(targetBot) ? targetBot : SecretaryBotId;
                CheckBrowserRequest(bid, cleanHost, "", "");
                JsonValue data = InvokeSync("browser.siteDecision",
                    JsonValue.Object().Set("botId", bid ?? "").Set("host", cleanHost).Set("allow", allow),
                    15000);
                lock (stateLock) { surfacedBrowserGates.Remove("site:" + cleanHost); }
                MaybeEmitBrowserGate(ParseBrowserStatus(bid, data));
                return allow ? (I18n.T("已将网站加入允许列表 ", "Allowed ") + cleanHost) : (I18n.T("已拒绝访问 ", "Access denied for ") + cleanHost);
            }, onDone);
        }

        public void ToggleBrowserTakeoverAsync(string botId, string action, string expectedSession, Action<bool, string> onDone)
        {
            string targetBot = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();
            string normAction = (action ?? "").Trim().ToLowerInvariant();
            if (normAction != "request" && normAction != "resume" && normAction != "mark_expired")
            { SafeInvoke(onDone, false, I18n.T("无法识别该接管操作", "Unknown browser action.")); return; }

            RunBoolAsync(true, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                string bid = !string.IsNullOrEmpty(targetBot) ? targetBot : SecretaryBotId;
                CheckBrowserRequest(bid, "", expectedSession, normAction);
                JsonValue data = InvokeSync("browser.takeover",
                    JsonValue.Object().Set("botId", bid ?? "").Set("action", normAction),
                    15000);
                MaybeEmitBrowserGate(ParseBrowserStatus(bid, data));
                if (normAction == "resume") return I18n.T("已交还给桌宠继续操作网页", "The assistant is in control again.");
                if (normAction == "mark_expired") return I18n.T("已标记登录失效，等你重新登录", "Sign-in expired. Please sign in again.");
                return I18n.T("已切换为人工接管网页", "You’re in control of the browser.");
            }, onDone);
        }

        // ── Safe Multi-File & Folder Feeding (NEVER modifies original desktop files!) ──

        public void SendDroppedFilesAsync(string targetBotId, string[] filePaths, string promptText, Action<string> onAccepted, Action<string> onError)
        {
            if (filePaths == null || filePaths.Length == 0) { SafeInvoke(onError, I18n.T("没有收到可投喂的文件或文件夹", "Choose files or folders to share.")); return; }
            string target = string.IsNullOrWhiteSpace(targetBotId) ? activeBotId : targetBotId.Trim();
            string prompt = string.IsNullOrWhiteSpace(promptText) ? I18n.T("请帮我看看这些资料，总结重点和后续建议。", "Review these materials and summarize the key points and next steps.") : promptText;
            SendToConversationAsync(target, null, prompt, null, filePaths,
                delegate(string cid, string notice) { SafeInvoke(onAccepted, notice); }, onError);
        }

        // ── Leader Knowledge / Memory Bridge ──────────────────────────────────

        public void SaveToLeaderKnowledgeAsync(string botId, string title, string text, Action<bool, string> onDone)
        {
            SaveKnowledgeAsync(botId, title, text, false, onDone);
        }

        public void SaveFileToLeaderKnowledgeAsync(string botId, string title, string path, Action<bool, string> onDone)
        {
            SaveKnowledgeAsync(botId, title, path, true, onDone);
        }

        void SaveKnowledgeAsync(string botId, string title, string textOrFilePath, bool fromFile, Action<bool, string> onDone)
        {
            string targetBot = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();
            RunBoolAsync(true, I18n.T("本地助手尚未就绪", "The local assistant isn’t ready."), delegate
            {
                if (string.IsNullOrEmpty(targetBot)) throw new Exception(I18n.T("未找到对应的桌宠总管", "Assistant not found."));

                string cleanTitle = string.IsNullOrWhiteSpace(title) ? I18n.T("参考资料", "Reference") : title.Trim();
                if (cleanTitle.Length > 60) cleanTitle = cleanTitle.Substring(0, 60);
                string rawInput = (textOrFilePath ?? "").Trim();
                if (rawInput.Length == 0) throw new Exception(I18n.T("没有可保存的资料内容", "There’s nothing to save."));

                if (fromFile)
                {
                    if (Directory.Exists(rawInput))
                    {
                        rawInput = BuildSafeFolderListingNote(rawInput, 40);
                        fromFile = false;
                    }
                    else if (!File.Exists(rawInput)) throw new IOException(I18n.T("找不到文件 ", "File not found — ") + Path.GetFileName(rawInput));
                }
                string cid = EnsureConversationForBot(targetBot);
                string savedRelPath;
                string memoryLine;

                if (fromFile)
                {
                    FileInfo fi = new FileInfo(rawInput);
                    if (fi.Length <= 0) throw new Exception(I18n.T("文件是空的，无法存入资料库", "Empty files can’t be saved to the library."));
                    if (fi.Length > MaxDropFileBytes) throw new Exception(I18n.T("文件超过 20 MB，无法直接存入资料库", "Choose a file of 20 MB or less."));

                    JsonValue inlineAtt;
                    savedRelPath = UploadOrCopyFileForBotSync(targetBot, cid, rawInput, fi.Name, fi.Length, out inlineAtt);
                    if (string.IsNullOrWhiteSpace(savedRelPath)) throw new IOException(I18n.T("文件保存未确认，请检查资料库后重试", "Couldn’t confirm the file was saved. Check the library and try again."));
                    memoryLine = I18n.T("参考资料《", "Reference “") + cleanTitle + I18n.T("》已存入工作区：", "” saved in the workspace at ") + savedRelPath;
                }
                else
                {
                    byte[] mdBytes = Encoding.UTF8.GetBytes("# " + cleanTitle + "\r\n\r\n" + rawInput + "\r\n");
                    string safeFile = "note-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + "-" +
                        Guid.NewGuid().ToString("N").Substring(0, 8) + "-" + SanitizeFileName(cleanTitle) + ".md";

                    if (mdBytes.Length <= MaxInlineUploadBytes && !string.IsNullOrEmpty(cid))
                    {
                        JsonValue att = UploadInlineBytesSync(cid, safeFile, mdBytes, 20000);
                        savedRelPath = att != null ? att.GetString("path") : "";
                    }
                    else savedRelPath = WriteBytesToBotUploads(targetBot, safeFile, mdBytes);

                    if (string.IsNullOrWhiteSpace(savedRelPath)) throw new IOException(I18n.T("资料保存未确认，请检查资料库后重试", "Couldn’t confirm the note was saved. Check the library and try again."));
                    memoryLine = I18n.T("参考资料《", "Reference “") + cleanTitle + I18n.T("》：", "” — ") + CompactOneLine(rawInput, 120);
                }

                try { AppendMemoryContextLineSync(targetBot, memoryLine); }
                catch (Exception ex) { throw new Exception(I18n.T("资料已保存，写入长期记忆失败。", "Saved to the library. Couldn’t update memory. ") + ex.Message, ex); }
                string botName = GetBotName(targetBot);
                return string.IsNullOrEmpty(savedRelPath)
                    ? (I18n.T("已存入「", "Saved to ") + botName + I18n.T("」的长期记忆", "’s memory"))
                    : (I18n.T("已存入「", "Saved to ") + botName + I18n.T("」的资料库与长期记忆（", "’s library and memory (") + savedRelPath + I18n.T("）", ")"));
            }, onDone);
        }

        // ── Markdown Working Handbook (.md), Team Importer & Leader Management ──

        public void OpenOrExportLeaderHandbookAsync(string botId, bool launchEditor, Action<string, string> onDone)
        {
            string targetBot = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();
            if (string.IsNullOrEmpty(targetBot))
            {
                SafeInvoke(onDone, null, I18n.T("未指定要打开工作守则的桌宠总管", "Choose a lead to view their handbook."));
                return;
            }
            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                string mdPath = ExportLeaderHandbookSync(targetBot, launchEditor);
                SafeInvoke(onDone, mdPath, null);
            }, delegate(string err) { SafeInvoke(onDone, null, err); });
        }

        public bool SyncLeaderHandbookFromFile(string mdFilePath, out string error)
        {
            lock (handbookSyncLock) return SyncHandbookLocked(mdFilePath, out error);
        }

        bool SyncHandbookLocked(string mdFilePath, out string error)
        {
            error = null;
            if (!ready) { error = I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."); return false; }
            string fullPath = (mdFilePath ?? "").Trim().Trim('"');
            if (fullPath.Length == 0 || !File.Exists(fullPath))
            {
                error = I18n.T("找不到指定的工作守则文件", "Handbook file not found.");
                return false;
            }

            try
            {
                byte[] rawBytes = ReadFileWithRetry(fullPath);
                string rawText = DecodeTextBytesAuto(rawBytes);
                string botId = ResolveHandbookBotId(fullPath, rawText);
                if (string.IsNullOrEmpty(botId))
                {
                    error = I18n.T("无法从文件名或文件头识别对应的桌宠编号（botId）", "Couldn’t find a botId in the file name or header.");
                    return false;
                }

                JsonValue currentBotJson = FetchSingleBotJsonSync(botId);
                if (currentBotJson == null)
                {
                    error = I18n.T("未找到对应的桌宠总管（", "Assistant not found (") + botId + I18n.T("）", ")");
                    return false;
                }

                string curName = currentBotJson.GetString("name", I18n.T("小蜜", "Honey"));
                string curRole = currentBotJson.GetString("role", I18n.T("私人助理总管", "Personal assistant"));
                string curPersona = currentBotJson.GetString("persona", "");
                JsonValue snapshot = ReadHandbookSnapshot(fullPath);

                string nextName, nextRole, nextPersona;
                bool hasMemorySection;
                bool sawSkillsSection;
                List<ParsedHandbookSkill> parsedSkills;
                List<string> prefLines, ctxLines, factLines;
                ParseHandbookForSync(
                    rawText, curName, curRole, curPersona,
                    out nextName, out nextRole, out nextPersona,
                    out sawSkillsSection, out parsedSkills,
                    out hasMemorySection, out prefLines, out ctxLines, out factLines);

                JsonValue memoryEdit = hasMemorySection ?
                    PrepareMemoryEdit(botId, snapshot, prefLines, ctxLines, factLines) : null;
                JsonValue patch = JsonValue.Object();
                if (snapshot.GetString("name") != Fingerprint(nextName) && nextName != curName)
                    patch.Set("name", nextName);
                if (snapshot.GetString("role") != Fingerprint(nextRole) && nextRole != curRole)
                    patch.Set("role", nextRole);
                if (snapshot.GetString("persona") != Fingerprint(nextPersona) && nextPersona != curPersona)
                    patch.Set("persona", nextPersona);
                if (sawSkillsSection && snapshot.GetString("skills") != SkillFingerprint(parsedSkills))
                {
                    List<JsonValue> existingSkills = currentBotJson.GetArray("skills");
                    ReconcileSkillIdsFromExisting(parsedSkills, existingSkills);
                    if (!AreSkillsEqual(existingSkills, parsedSkills))
                        patch.Set("skills", BuildSkillsJsonArray(parsedSkills));
                }
                JsonValue updatedBotJson = currentBotJson;
                if (patch.ObjVal.Count > 0)
                    updatedBotJson = InvokeSync("bot.update", JsonValue.Object().Set("id", botId).Set("patch", patch), 15000);
                if (memoryEdit != null) InvokeSync("memory.set", memoryEdit, 12000);

                StampSelfWrittenHandbook(fullPath, rawBytes);

                LeaderBotView parsedView = ParseBot(updatedBotJson);
                if (parsedView != null && !string.IsNullOrEmpty(parsedView.Id))
                {
                    lock (stateLock)
                    {
                        string cid;
                        if (botToConv.TryGetValue(parsedView.Id, out cid)) parsedView.ConversationId = cid;
                        allBots[parsedView.Id] = parsedView;
                    }
                }
                else
                {
                    BootstrapFromEngine();
                }

                EmitLeadersChangedNow();
                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public void ImportMarkdownRoleOrTeamAsync(string fileOrFolderPath, Action<string, string, int, string> onDone)
        {
            string targetPath = (fileOrFolderPath ?? "").Trim().Trim('"');
            if (targetPath.Length == 0)
            {
                SafeInvoke(onDone, null, null, 0, I18n.T("请先选择要导入的 .md 角色文件或专家团文件夹", "Choose a Markdown role file or a team folder."));
                return;
            }

            bool isFile = File.Exists(targetPath);
            bool isDir = !isFile && Directory.Exists(targetPath);
            if (!isFile && !isDir)
            {
                SafeInvoke(onDone, null, null, 0, I18n.T("找不到指定的文件或文件夹：", "File or folder not found — ") + targetPath);
                return;
            }
            if (isFile && !IsMarkdownExtension(targetPath))
            {
                SafeInvoke(onDone, null, null, 0, I18n.T("请选择 .md 格式的角色说明文件，或包含 .md 成员的专家团文件夹", "Choose a .md role file or a folder with .md member profiles."));
                return;
            }

            QueueReady(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."), delegate
            {
                if (isFile)
                {
                    MarkdownRoleSpec singleSpec = ParseMarkdownRoleFile(targetPath);
                    LeaderBotView leadBot = CreateBotFromMarkdownSpecSync(singleSpec, true, false);
                    EnsureConversationForBot(leadBot.Id);
                    BootstrapFromEngine();
                    try { ExportLeaderHandbookSync(leadBot.Id, false); } catch { }
                    EmitLeadersChangedNow();
                    SafeInvoke(onDone, leadBot.Id, leadBot.Name, 0, null);
                    return;
                }

                string teamName;
                string configuredLeadSlug;
                List<string> mdFiles = DiscoverTeamMarkdownFiles(targetPath, out teamName, out configuredLeadSlug);
                if (mdFiles.Count == 0)
                {
                    SafeInvoke(onDone, null, null, 0, I18n.T("该文件夹中没有找到可用的 .md 角色定义文件", "No usable .md profiles in this folder."));
                    return;
                }

                List<MarkdownRoleSpec> specs = new List<MarkdownRoleSpec>(mdFiles.Count);
                for (int i = 0; i < mdFiles.Count; i++)
                    specs.Add(ParseMarkdownRoleFile(mdFiles[i]));

                int leadIdx = PickLeadSpecIndex(specs, configuredLeadSlug);
                MarkdownRoleSpec leadSpec = specs[leadIdx];
                LeaderBotView teamLead = CreateBotFromMarkdownSpecSync(leadSpec, true, false);

                List<string> specialistIds = new List<string>();
                for (int i = 0; i < specs.Count; i++)
                {
                    if (i == leadIdx) continue;
                    LeaderBotView specBot = CreateBotFromMarkdownSpecSync(specs[i], false, true);
                    if (specBot != null && !string.IsNullOrEmpty(specBot.Id))
                        specialistIds.Add(specBot.Id);
                }

                if (specialistIds.Count > 0)
                {
                    string baseGroupName = !string.IsNullOrWhiteSpace(teamName) ? teamName : (teamLead.Name + I18n.T("专家团", "Expert team"));
                    CreateSectionForTeamSync(baseGroupName, teamLead.Id, specialistIds);
                }

                EnsureConversationForBot(teamLead.Id);
                BootstrapFromEngine();
                try { ExportLeaderHandbookSync(teamLead.Id, false); } catch { }
                EmitLeadersChangedNow();
                SafeInvoke(onDone, teamLead.Id, teamLead.Name, specialistIds.Count, null);
            }, delegate(string err) { SafeInvoke(onDone, null, null, 0, err); });
        }

        public void UpdateLeaderProfileAsync(string botId, string newName, string newRole, Action<bool, string> onDone)
        {
            if (!ready) { SafeInvoke(onDone, false, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet.")); return; }
            string targetId = (botId ?? "").Trim();
            if (targetId.Length == 0) { SafeInvoke(onDone, false, I18n.T("未指定要修改的桌宠总管", "Choose an assistant to edit.")); return; }

            string cleanName = ClipText((newName ?? "").Trim(), 40);
            if (cleanName.Length == 0) { SafeInvoke(onDone, false, I18n.T("桌宠名字不能为空", "Enter a name for the pet.")); return; }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string cleanRole = ClipText((newRole ?? "").Trim(), 80);
                    JsonValue patch = JsonValue.Object().Set("name", cleanName);
                    if (cleanRole.Length > 0) patch.Set("role", cleanRole);

                    JsonValue updated = InvokeSync("bot.update",
                        JsonValue.Object().Set("id", targetId).Set("patch", patch), 12000);
                    LeaderBotView parsed = ParseBot(updated);
                    if (parsed != null && !string.IsNullOrEmpty(parsed.Id))
                    {
                        lock (stateLock)
                        {
                            string cid;
                            if (botToConv.TryGetValue(parsed.Id, out cid)) parsed.ConversationId = cid;
                            allBots[parsed.Id] = parsed;
                        }
                    }

                    if (HasExistingHandbookOnDisk(targetId))
                    {
                        try { ExportLeaderHandbookSync(targetId, false, false); } catch { }
                    }

                    EmitLeadersChangedNow();
                    SafeInvoke(onDone, true, null);
                }
                catch (Exception ex)
                {
                    SafeInvoke(onDone, false, ex.Message);
                }
            });
        }

        public void DismissLeaderAsync(string botId, Action<bool, string> onDone)
        {
            if (!ready) { SafeInvoke(onDone, false, I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet.")); return; }
            string targetId = (botId ?? "").Trim();
            if (targetId.Length == 0) { SafeInvoke(onDone, false, I18n.T("请先选择要移出班子的桌宠总管", "Choose an assistant to remove.")); return; }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string guardMsg = null;
                    lock (stateLock)
                    {
                        LeaderBotView targetView;
                        string targetName = allBots.TryGetValue(targetId, out targetView) && targetView != null
                            ? targetView.OriginalName : "小蜜";

                        bool isPrimarySec = (!string.IsNullOrEmpty(secretaryBotId) && string.Equals(targetId, secretaryBotId, StringComparison.Ordinal)) ||
                                            (string.IsNullOrEmpty(secretaryBotId) && string.Equals(targetName, "小蜜", StringComparison.Ordinal));
                        if (isPrimarySec)
                        {
                            guardMsg = I18n.T("「", "“") + (targetView != null ? targetView.Name : targetName) + I18n.T("」是常驻主理秘书，不能移出班子哦。", "” is the permanent lead assistant and can’t be removed.");
                        }
                        else
                        {
                            List<LeaderBotView> vis = GetVisibleLeadersLocked();
                            int others = 0;
                            for (int i = 0; i < vis.Count; i++)
                                if (!string.Equals(vis[i].Id, targetId, StringComparison.Ordinal)) others++;
                            if (others < 1)
                                guardMsg = I18n.T("班子里至少要留一位桌宠总管当家，不能把最后一位也移出哦。", "Keep at least one lead on the team.");
                        }
                    }

                    if (!string.IsNullOrEmpty(guardMsg))
                    {
                        SafeInvoke(onDone, false, guardMsg);
                        return;
                    }

                    List<string> removedHiddenIds = RemoveOwnedHiddenTeamMembersSync(targetId);
                    InvokeSync("bot.remove", JsonValue.Object().Set("id", targetId), 15000);

                    bool hadState;
                    lock (stateLock)
                    {
                        allBots.Remove(targetId);
                        hadState = botStates.Remove(targetId);
                        RemoveBotConvMappingsLocked(targetId);

                        for (int i = 0; i < removedHiddenIds.Count; i++)
                        {
                            string hid = removedHiddenIds[i];
                            allBots.Remove(hid);
                            if (botStates.Remove(hid)) hadState = true;
                            RemoveBotConvMappingsLocked(hid);
                        }
                        if (hadState) RescheduleDoneClearTimerLocked();

                        if (string.Equals(activeBotId, targetId, StringComparison.Ordinal) || !allBots.ContainsKey(activeBotId))
                        {
                            if (!string.IsNullOrEmpty(secretaryBotId) && allBots.ContainsKey(secretaryBotId))
                                activeBotId = secretaryBotId;
                            else
                            {
                                List<LeaderBotView> rem = GetVisibleLeadersLocked();
                                activeBotId = rem.Count > 0 ? rem[0].Id : "";
                            }
                            string nextCid;
                            activeConversationId = (!string.IsNullOrEmpty(activeBotId) && botToConv.TryGetValue(activeBotId, out nextCid))
                                ? nextCid : "";
                        }
                    }

                    EmitLeadersChangedNow();
                    if (hadState) ScheduleEmit(false, true);
                    SafeInvoke(onDone, true, null);
                }
                catch (Exception ex)
                {
                    SafeInvoke(onDone, false, ex.Message);
                }
            });
        }

        // ── Handbook Export, Debounced Watcher & Markdown Parsing Helpers ─────

        string ExportLeaderHandbookSync(string botId, bool launchEditor)
        {
            return ExportLeaderHandbookSync(botId, launchEditor, true);
        }

        string ExportLeaderHandbookSync(string botId, bool launchEditor, bool syncDiskFirst)
        {
            lock (handbookSyncLock) return ExportHandbookLocked(botId, launchEditor, syncDiskFirst);
        }

        string ExportHandbookLocked(string botId, bool launchEditor, bool syncDiskFirst)
        {
            JsonValue botJson = FetchSingleBotJsonSync(botId);
            if (botJson == null) throw new Exception(I18n.T("未找到对应的桌宠总管（", "Assistant not found (") + botId + I18n.T("）", ")"));

            string dir = DefaultHandbooksDir;
            Directory.CreateDirectory(dir);
            EnsureHandbookWatcher(dir);

            string initialName = botJson.GetString("name", I18n.T("小蜜", "Honey")).Trim();
            if (initialName.Length == 0) initialName = I18n.T("小蜜", "Honey");
            string candidatePath = Path.Combine(dir, SanitizeHandbookBaseName(initialName) + "_" + SanitizeFileName(botId) + ".md");

            string existingPath = FindExistingHandbookPathOnDisk(dir, botId, candidatePath);
            byte[] existingBytes = null;
            if (!string.IsNullOrEmpty(existingPath) && File.Exists(existingPath))
            {
                existingBytes = ReadFileWithRetry(existingPath);
                if (existingBytes == null || existingBytes.Length == 0)
                    throw new IOException(I18n.T("本地守则为空或正在保存，未覆盖文件，请稍后再打开。", "The local handbook is empty or being saved. We left it untouched. Try again later."));
                if (!IsSelfWrittenHandbookEcho(existingPath, existingBytes))
                {
                    if (!syncDiskFirst) return existingPath;
                    string syncErr;
                    if (!SyncLeaderHandbookFromFile(existingPath, out syncErr))
                    {
                        SafeInvoke(HandbookSyncError, I18n.T("已保留本地守则。", "Kept your local handbook.") + syncErr);
                        if (launchEditor) Process.Start(new ProcessStartInfo(existingPath) { UseShellExecute = true });
                        return existingPath;
                    }
                    JsonValue refreshed = FetchSingleBotJsonSync(botId);
                    if (refreshed != null) botJson = refreshed;
                }
            }

            string name = botJson.GetString("name", I18n.T("小蜜", "Honey")).Trim();
            if (name.Length == 0) name = I18n.T("小蜜", "Honey");
            string role = botJson.GetString("role", I18n.T("私人助理总管", "Personal assistant")).Trim();
            string persona = botJson.GetString("persona", "").Trim();
            List<JsonValue> skills = botJson.GetArray("skills");

            JsonValue memory = InvokeSync("memory.get", JsonValue.Object().Set("botId", botId), 10000);
            List<string> prefLines = ReadMemoryLines(memory, "preference");
            List<string> ctxLines = ReadMemoryLines(memory, "context");
            List<string> factLines = ReadMemoryLines(memory, "fact");

            StringBuilder sb = new StringBuilder(1024);
            sb.AppendLine(I18n.T("<!-- CapyCursor 桌宠工作守则 | botId: ", "<!-- CapyCursor handbook | botId: ") + botId + " -->");
            sb.AppendLine(I18n.T("<!-- 修改并保存本文件后，桌宠会自动读取并立刻按新规矩干活 -->", "<!-- The assistant applies changes as soon as you save this file. -->"));
            sb.AppendLine();
            sb.AppendLine("# " + name);
            sb.AppendLine();
            sb.AppendLine(I18n.T("## 岗位定位", "## Role"));
            sb.AppendLine(string.IsNullOrEmpty(role) ? I18n.T("统筹安排任务并协助你处理日常工作", "Coordinate tasks and help with everyday work.") : role);
            sb.AppendLine();
            sb.AppendLine(I18n.T("## 做事铁律与说话风格", "## Instructions and tone"));
            sb.AppendLine(string.IsNullOrEmpty(persona) ? I18n.T("先给清晰结论，全程讲人话，改动文件或外发前先问过你。", "Lead with the answer. Use plain language. Ask before changing files or sending anything.") : persona);
            sb.AppendLine();
            sb.AppendLine(I18n.T("## 掌握的做法", "## Skills"));
            int writtenSkills = 0;
            if (skills != null)
            {
                for (int i = 0; i < skills.Count; i++)
                {
                    JsonValue sk = skills[i];
                    if (sk == null || sk.Kind != JsonKind.Object) continue;
                    string skName = sk.GetString("name", "").Trim();
                    if (skName.Length == 0) continue;
                    string skWhen = sk.GetString("when", "").Trim();
                    List<string> steps = sk.GetStringList("steps");
                    sb.Append("- **").Append(skName).Append("**");
                    if (skWhen.Length > 0) sb.Append(I18n.T("（适用时机：", " (")).Append(skWhen).Append(I18n.T("）", ")"));
                    sb.AppendLine();
                    for (int s = 0; s < steps.Count; s++)
                        sb.AppendLine("  " + (s + 1) + ". " + steps[s]);
                    writtenSkills++;
                }
            }
            if (writtenSkills == 0)
                sb.AppendLine(I18n.T("<!-- 暂无专门登记的固定做法 -->", "<!-- No saved skills yet. -->"));
            sb.AppendLine();
            sb.AppendLine(I18n.T("## 长期记忆", "## Long-term memory"));
            sb.AppendLine();
            AppendHandbookMemorySegment(sb, I18n.T("稳定偏好", "Preferences"), prefLines, I18n.T("<!-- 每行写一条长期规矩，例如：- 回复一律用简体中文大白话 -->", "<!-- One preference per line, e.g. - Use plain English. -->"));
            sb.AppendLine();
            AppendHandbookMemorySegment(sb, I18n.T("项目背景", "Project context"), ctxLines, I18n.T("<!-- 每行写一条常驻背景，例如：- 主要工作目录在 D:\\项目 -->", "<!-- One detail per line, e.g. - The main project folder is D:\\Projects. -->"));
            sb.AppendLine();
            AppendHandbookMemorySegment(sb, I18n.T("近期事实", "Recent facts"), factLines, I18n.T("<!-- 每行写一条近期进展，例如：- 本周正在跟进季度复盘 -->", "<!-- One update per line, e.g. - This week we are reviewing the quarter. -->"));

            string safeName = SanitizeHandbookBaseName(name);
            string mdPath = Path.Combine(dir, safeName + "_" + SanitizeFileName(botId) + ".md");
            byte[] utf8BomBytes = EncodeUtf8WithBom(sb.ToString());

            // 保留原路径，避免重命名后删掉用户另存的同名守则。
            if (existingBytes != null)
            {
                mdPath = existingPath;
                if (ComputeSha256Hex(existingBytes) != ComputeSha256Hex(ReadFileWithRetry(mdPath)))
                    throw new IOException(I18n.T("守则在打开期间已被改动，已保留本地版本，请再打开一次。", "The handbook changed while opening. Your local copy is safe. Open it again."));
            }
            if (existingBytes == null || ComputeSha256Hex(existingBytes) != ComputeSha256Hex(utf8BomBytes))
                AtomicFile.WriteAllBytesAtomic(mdPath, utf8BomBytes, true);
            StampSelfWrittenHandbook(mdPath, utf8BomBytes);

            if (launchEditor)
                Process.Start(new ProcessStartInfo(mdPath) { UseShellExecute = true });

            return mdPath;
        }

        static byte[] EncodeUtf8WithBom(string text)
        {
            byte[] body = Encoding.UTF8.GetBytes(text ?? "");
            byte[] full = new byte[3 + body.Length];
            full[0] = 0xEF;
            full[1] = 0xBB;
            full[2] = 0xBF;
            if (body.Length > 0) Buffer.BlockCopy(body, 0, full, 3, body.Length);
            return full;
        }

        static void AppendHandbookMemorySegment(StringBuilder sb, string label, List<string> lines, string emptyComment)
        {
            sb.AppendLine("### " + label);
            if (lines != null && lines.Count > 0)
            {
                for (int i = 0; i < lines.Count; i++)
                {
                    string ln = (lines[i] ?? "").Trim();
                    if (ln.Length > 0) sb.AppendLine("- " + ln);
                }
            }
            else
            {
                sb.AppendLine(emptyComment);
            }
        }

        static string SanitizeHandbookBaseName(string name)
        {
            string s = SanitizeFileName(name);
            s = s.Replace(' ', '_');
            while (s.IndexOf("__", StringComparison.Ordinal) >= 0) s = s.Replace("__", "_");
            s = s.Trim('_', '.');
            if (s.Length == 0) s = I18n.T("桌宠守则", "Handbook");
            return s.Length > 32 ? s.Substring(0, 32) : s;
        }

        bool HasExistingHandbookOnDisk(string botId)
        {
            return !string.IsNullOrEmpty(FindExistingHandbookPathOnDisk(DefaultHandbooksDir, botId, null));
        }

        static string FindExistingHandbookPathOnDisk(string dir, string botId, string preferredPath)
        {
            try
            {
                if (!string.IsNullOrEmpty(preferredPath) && File.Exists(preferredPath))
                    return preferredPath;
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return null;
                string suffix = "_" + SanitizeFileName(botId) + ".md";
                string[] files = Directory.GetFiles(dir, "*.md");
                for (int i = 0; i < files.Length; i++)
                    if (files[i].EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) return files[i];
            }
            catch { }
            return null;
        }

        void EnsureHandbookWatcher(string dir)
        {
            if (disposed) return;
            lock (handbookWatchLock)
            {
                if (handbookWatcher != null) return;
                try
                {
                    Directory.CreateDirectory(dir);
                    FileSystemWatcher fsw = new FileSystemWatcher(dir, "*.md");
                    fsw.IncludeSubdirectories = false;
                    fsw.NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite | NotifyFilters.Size;
                    FileSystemEventHandler onFs = delegate(object s, FileSystemEventArgs e)
                    {
                        QueueHandbookWatchPath(e != null ? e.FullPath : null);
                    };
                    RenamedEventHandler onRen = delegate(object s, RenamedEventArgs e)
                    {
                        QueueHandbookWatchPath(e != null ? e.FullPath : null);
                    };
                    fsw.Changed += onFs;
                    fsw.Created += onFs;
                    fsw.Renamed += onRen;
                    fsw.EnableRaisingEvents = true;
                    handbookWatcher = fsw;
                }
                catch { }
            }
        }

        void QueueHandbookWatchPath(string fullPath)
        {
            if (disposed || string.IsNullOrWhiteSpace(fullPath)) return;
            string fileName = Path.GetFileName(fullPath);
            if (string.IsNullOrEmpty(fileName) || fileName[0] == '.' || fileName[0] == '~') return;
            if (!IsMarkdownExtension(fileName)) return;

            lock (handbookWatchLock)
            {
                if (disposed) return;
                try { pendingHandbookPaths.Add(Path.GetFullPath(fullPath)); }
                catch { return; }
                try { handbookWatchTimer.Change(HandbookDebounceMs, Timeout.Infinite); } catch { }
            }
        }

        void OnHandbookWatcherDebounceTick(object unused)
        {
            if (disposed || !ready) return;
            List<string> paths = null;
            lock (handbookWatchLock)
            {
                if (pendingHandbookPaths.Count > 0)
                {
                    paths = new List<string>(pendingHandbookPaths);
                    pendingHandbookPaths.Clear();
                }
            }
            if (paths == null) return;

            for (int i = 0; i < paths.Count; i++)
            {
                if (disposed || !ready) return;
                string p = paths[i];
                try
                {
                    if (!File.Exists(p)) continue;
                    byte[] bytes = ReadFileWithRetry(p);
                    if (IsSelfWrittenHandbookEcho(p, bytes)) continue;

                    string rawText = DecodeTextBytesAuto(bytes);
                    string bid = ResolveHandbookBotId(p, rawText);
                    if (string.IsNullOrEmpty(bid) || !HasKnownBot(bid)) continue;

                    string syncErr;
                    if (!SyncLeaderHandbookFromFile(p, out syncErr))
                    {
                        string msg = I18n.T("工作守则「", "Couldn’t sync the saved handbook “") + Path.GetFileName(p) + I18n.T("」保存后未能同步：", "”. ") +
                            (string.IsNullOrWhiteSpace(syncErr) ? I18n.T("请检查文件内容是否完整", "Make sure the file is complete.") : syncErr);
                        SafeInvoke(HandbookSyncError, msg);
                    }
                }
                catch (Exception ex)
                {
                    SafeInvoke(HandbookSyncError, I18n.T("读取工作守则「", "Couldn’t read the handbook “") + Path.GetFileName(p) + I18n.T("」失败：", "”. ") + ex.Message);
                }
            }
        }

        bool HasKnownBot(string botId)
        {
            lock (stateLock) { return allBots.ContainsKey(botId); }
        }

        void StampSelfWrittenHandbook(string fullPath, byte[] bytes)
        {
            if (string.IsNullOrEmpty(fullPath) || bytes == null) return;
            string norm;
            try { norm = Path.GetFullPath(fullPath); } catch { norm = fullPath; }
            string hash = ComputeSha256Hex(bytes);
            RememberHandbook(norm, bytes, hash);
            lock (handbookWatchLock)
            {
                selfWrittenHandbooks[norm] = hash;
            }
        }

        bool IsSelfWrittenHandbookEcho(string fullPath, byte[] currentBytes)
        {
            if (string.IsNullOrEmpty(fullPath) || currentBytes == null) return false;
            string norm;
            try { norm = Path.GetFullPath(fullPath); } catch { norm = fullPath; }
            string curHash = ComputeSha256Hex(currentBytes);
            lock (handbookWatchLock)
            {
                string stampHash;
                if (selfWrittenHandbooks.TryGetValue(norm, out stampHash)) return stampHash == curHash;
            }
            return ReadHandbookSnapshot(norm).GetString("file") == curHash;
        }

        void DisposeHandbookWatcher()
        {
            lock (handbookWatchLock)
            {
                pendingHandbookPaths.Clear();
                try { handbookWatchTimer.Dispose(); } catch { }
                if (handbookWatcher != null)
                {
                    try { handbookWatcher.EnableRaisingEvents = false; } catch { }
                    try { handbookWatcher.Dispose(); } catch { }
                    handbookWatcher = null;
                }
            }
        }

        static string ComputeSha256Hex(byte[] data)
        {
            using (SHA256 sha = SHA256.Create())
            {
                byte[] h = sha.ComputeHash(data ?? new byte[0]);
                StringBuilder sb = new StringBuilder(h.Length * 2);
                for (int i = 0; i < h.Length; i++) sb.Append(h[i].ToString("x2"));
                return sb.ToString();
            }
        }

        static byte[] ReadFileWithRetry(string path)
        {
            Exception lastEx = null;
            for (int attempt = 0; attempt < 4; attempt++)
            {
                try
                {
                    using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    using (MemoryStream ms = new MemoryStream())
                    {
                        fs.CopyTo(ms);
                        return ms.ToArray();
                    }
                }
                catch (IOException ex)
                {
                    lastEx = ex;
                    if (attempt < 3) Thread.Sleep(40);
                }
            }
            throw lastEx ?? new IOException(I18n.T("无法读取文件：", "Couldn’t read the file. ") + path);
        }

        // Auto-detect UTF-8/UTF-16 BOM, then try strict UTF-8, falling back to GB18030/GBK for legacy Notepad ANSI saves.
        static string DecodeTextBytesAuto(byte[] bytes)
        {
            if (bytes == null || bytes.Length == 0) return "";

            if (bytes.Length >= 3 && bytes[0] == 0xEF && bytes[1] == 0xBB && bytes[2] == 0xBF)
            {
                try { return StripUtf8Bom(new UTF8Encoding(false, true).GetString(bytes, 3, bytes.Length - 3)); }
                catch { return StripUtf8Bom(Encoding.UTF8.GetString(bytes, 3, bytes.Length - 3)); }
            }
            if (bytes.Length >= 4 && bytes[0] == 0xFF && bytes[1] == 0xFE && bytes[2] == 0x00 && bytes[3] == 0x00)
                return StripUtf8Bom(Encoding.UTF32.GetString(bytes, 4, bytes.Length - 4));
            if (bytes.Length >= 2 && bytes[0] == 0xFF && bytes[1] == 0xFE)
                return StripUtf8Bom(Encoding.Unicode.GetString(bytes, 2, bytes.Length - 2));
            if (bytes.Length >= 2 && bytes[0] == 0xFE && bytes[1] == 0xFF)
                return StripUtf8Bom(Encoding.BigEndianUnicode.GetString(bytes, 2, bytes.Length - 2));

            try
            {
                return StripUtf8Bom(new UTF8Encoding(false, true).GetString(bytes));
            }
            catch (DecoderFallbackException)
            {
                try { return StripUtf8Bom(Encoding.GetEncoding(54936).GetString(bytes)); }
                catch
                {
                    try { return StripUtf8Bom(Encoding.GetEncoding(936).GetString(bytes)); }
                    catch { return StripUtf8Bom(Encoding.Default.GetString(bytes)); }
                }
            }
        }

        static string StripUtf8Bom(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s[0] == '\uFEFF' ? s.Substring(1) : s;
        }

        JsonValue FetchSingleBotJsonSync(string botId)
        {
            if (string.IsNullOrWhiteSpace(botId)) return null;
            JsonValue arr = InvokeSync("bot.list", JsonValue.Object(), 12000);
            if (arr != null && arr.Kind == JsonKind.Array && arr.ArrVal != null)
            {
                for (int i = 0; i < arr.ArrVal.Count; i++)
                {
                    JsonValue b = arr.ArrVal[i];
                    if (b != null && string.Equals(b.GetString("id"), botId, StringComparison.Ordinal))
                        return b;
                }
            }
            return null;
        }

        static JsonValue ToJsonStringArray(List<string> items, int maxItems, int maxChars)
        {
            JsonValue arr = JsonValue.Array();
            if (items == null) return arr;
            for (int i = 0; i < items.Count && arr.ArrVal.Count < maxItems; i++)
            {
                string s = ClipText((items[i] ?? "").Trim(), maxChars);
                if (s.Length > 0) arr.Add(JsonValue.FromString(s));
            }
            return arr;
        }

        static void ParseRawMemoryMarkdown(string raw, List<string> pref, List<string> ctx, List<string> fact)
        {
            if (string.IsNullOrWhiteSpace(raw)) return;
            List<string> current = pref;
            string[] lines = raw.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string ln = lines[i].Trim();
                if (ln.Length == 0) continue;
                int hLevel;
                string hTitle;
                if (TryParseMarkdownHeading(ln, out hLevel, out hTitle))
                {
                    List<string> target = MapMemorySegmentList(hTitle, pref, ctx, fact);
                    if (target != null) current = target;
                    continue;
                }
                string clean = CleanBulletItem(ln);
                if (clean.Length > 0 && !current.Contains(clean))
                    current.Add(ClipText(clean, 200));
            }
        }

        static List<string> MapMemorySegmentList(string heading, List<string> pref, List<string> ctx, List<string> fact)
        {
            string h = (heading ?? "").Trim();
            if (string.Equals(h, "Preferences", StringComparison.OrdinalIgnoreCase) || h.IndexOf("稳定偏好", StringComparison.Ordinal) >= 0 || string.Equals(h, "preference", StringComparison.OrdinalIgnoreCase) || h.IndexOf("要守的规矩", StringComparison.Ordinal) >= 0)
                return pref;
            if (string.Equals(h, "Project context", StringComparison.OrdinalIgnoreCase) || h.IndexOf("项目背景", StringComparison.Ordinal) >= 0 || string.Equals(h, "context", StringComparison.OrdinalIgnoreCase) || h.IndexOf("该知道的背景", StringComparison.Ordinal) >= 0)
                return ctx;
            if (string.Equals(h, "Recent facts", StringComparison.OrdinalIgnoreCase) || h.IndexOf("近期事实", StringComparison.Ordinal) >= 0 || string.Equals(h, "fact", StringComparison.OrdinalIgnoreCase) || h.IndexOf("最近的事", StringComparison.Ordinal) >= 0)
                return fact;
            return null;
        }

        string ResolveHandbookBotId(string mdFilePath, string rawContent)
        {
            Dictionary<string, string> fm;
            string bodyAfterFm;
            ExtractYamlFrontmatter(rawContent ?? "", out fm, out bodyAfterFm);
            string fmBotId;
            if (fm.TryGetValue("botId", out fmBotId) && !string.IsNullOrWhiteSpace(fmBotId))
                return fmBotId.Trim();
            if (fm.TryGetValue("bot_id", out fmBotId) && !string.IsNullOrWhiteSpace(fmBotId))
                return fmBotId.Trim();

            // Check HTML header comment: <!-- ... botId: bot_xxx ... -->
            int commentIdx = (rawContent ?? "").IndexOf("botId:", StringComparison.OrdinalIgnoreCase);
            if (commentIdx >= 0 && commentIdx < 320)
            {
                int start = commentIdx + 6;
                int end = start;
                while (end < rawContent.Length && (rawContent[end] == ' ' || rawContent[end] == '\t')) end++;
                start = end;
                while (end < rawContent.Length)
                {
                    char c = rawContent[end];
                    if (c == ' ' || c == '\t' || c == '\r' || c == '\n' || c == '-' || c == '>')
                    {
                        if (c == '-' && end + 1 < rawContent.Length && rawContent[end + 1] != '-')
                        {
                            end++;
                            continue;
                        }
                        break;
                    }
                    end++;
                }
                if (end > start)
                {
                    string candidate = rawContent.Substring(start, end - start).Trim();
                    if (candidate.Length > 0) return candidate;
                }
            }

            // Match filename <SafeName>_<botId>.md against known bots first (handles bot_xxx underscores cleanly!)
            string stem = Path.GetFileNameWithoutExtension(mdFilePath ?? "") ?? "";
            if (stem.Length == 0) return "";

            lock (stateLock)
            {
                string bestMatch = "";
                foreach (string knownId in allBots.Keys)
                {
                    if (string.IsNullOrEmpty(knownId)) continue;
                    if (string.Equals(stem, knownId, StringComparison.OrdinalIgnoreCase) ||
                        stem.EndsWith("_" + knownId, StringComparison.OrdinalIgnoreCase))
                    {
                        if (knownId.Length > bestMatch.Length) bestMatch = knownId;
                    }
                }
                if (bestMatch.Length > 0) return bestMatch;
            }

            int botTag = stem.LastIndexOf("_bot_", StringComparison.OrdinalIgnoreCase);
            if (botTag >= 0 && botTag + 1 < stem.Length)
                return stem.Substring(botTag + 1);
            if (stem.StartsWith("bot_", StringComparison.OrdinalIgnoreCase))
                return stem;

            int lastUnderscore = stem.LastIndexOf('_');
            return (lastUnderscore >= 0 && lastUnderscore + 1 < stem.Length)
                ? stem.Substring(lastUnderscore + 1) : "";
        }

        static void ParseHandbookForSync(
            string rawText,
            string fallbackName, string fallbackRole, string fallbackPersona,
            out string outName, out string outRole, out string outPersona,
            out bool sawSkillsSection, out List<ParsedHandbookSkill> outSkills,
            out bool hasMemorySection,
            out List<string> prefLines, out List<string> ctxLines, out List<string> factLines)
        {
            outSkills = new List<ParsedHandbookSkill>();
            sawSkillsSection = false;
            prefLines = new List<string>();
            ctxLines = new List<string>();
            factLines = new List<string>();
            hasMemorySection = false;

            Dictionary<string, string> fm;
            string afterFm;
            ExtractYamlFrontmatter(rawText ?? "", out fm, out afterFm);
            string cleaned = StripHtmlComments(afterFm);
            string[] lines = cleaned.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            string parsedName = "";
            StringBuilder roleSb = new StringBuilder();
            StringBuilder personaSb = new StringBuilder();
            List<string> skillLines = new List<string>();
            bool sawRoleSection = false;
            bool sawPersonaSection = false;

            string activeH2 = "";
            List<string> activeMemSeg = null;
            bool inCodeFence = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string rawLine = lines[i];
                string trimmed = rawLine.Trim();
                if (trimmed.StartsWith("```", StringComparison.Ordinal))
                    inCodeFence = !inCodeFence;

                int level;
                string title;
                if (!inCodeFence && TryParseMarkdownHeading(trimmed, out level, out title))
                {
                    if (level == 1 && parsedName.Length == 0 && !IsGenericSectionHeading(title))
                    {
                        parsedName = ClipText(StripInlineMarkdown(title), 40);
                        continue;
                    }
                    if (level <= 2)
                    {
                        activeH2 = title;
                        activeMemSeg = null;
                        if (IsRoleHeading(title)) sawRoleSection = true;
                        else if (IsPersonaHeading(title)) sawPersonaSection = true;
                        else if (IsSkillsHeading(title)) sawSkillsSection = true;
                        else if (IsMemoryHeading(title))
                        {
                            hasMemorySection = true;
                            activeMemSeg = prefLines;
                        }
                        else
                        {
                            List<string> directSeg = MapMemorySegmentList(title, prefLines, ctxLines, factLines);
                            if (directSeg != null)
                            {
                                hasMemorySection = true;
                                activeH2 = "长期记忆";
                                activeMemSeg = directSeg;
                            }
                        }
                        continue;
                    }
                    if (level == 3 && IsMemoryHeading(activeH2))
                    {
                        hasMemorySection = true;
                        activeMemSeg = MapMemorySegmentList(title, prefLines, ctxLines, factLines);
                        continue;
                    }
                }

                if (IsRoleHeading(activeH2))
                {
                    if (trimmed.Length > 0)
                    {
                        if (roleSb.Length > 0) roleSb.Append(' ');
                        roleSb.Append(trimmed);
                    }
                }
                else if (IsPersonaHeading(activeH2))
                {
                    personaSb.AppendLine(rawLine);
                }
                else if (IsSkillsHeading(activeH2))
                {
                    skillLines.Add(rawLine);
                }
                else if (IsMemoryHeading(activeH2) && activeMemSeg != null)
                {
                    string item = CleanBulletItem(trimmed);
                    if (item.Length > 0 && !activeMemSeg.Contains(item))
                        activeMemSeg.Add(item);
                }
            }

            if (sawSkillsSection && skillLines.Count > 0)
                ParseExportedHandbookSkills(skillLines, outSkills, 20);

            if (parsedName.Length == 0)
            {
                string fmName = GetFirstNonEmpty(fm, "displayName.zh", "name", "title");
                if (!string.IsNullOrEmpty(fmName)) parsedName = ClipText(fmName, 40);
            }

            outName = parsedName.Length > 0 ? parsedName : ClipText(fallbackName, 40);
            string nextRoleStr = ClipText(roleSb.ToString().Trim(), 80);
            outRole = sawRoleSection ? (nextRoleStr.Length > 0 ? nextRoleStr : ClipText(fallbackRole, 80)) : ClipText(fallbackRole, 80);
            string nextPersonaStr = ClipText(personaSb.ToString().Trim(), 4000);
            outPersona = sawPersonaSection ? nextPersonaStr : fallbackPersona;
        }

        static void ReconcileSkillIdsFromExisting(List<ParsedHandbookSkill> parsed, List<JsonValue> existing)
        {
            if (parsed == null || existing == null || existing.Count == 0) return;
            Dictionary<string, string> idByName = new Dictionary<string, string>(StringComparer.Ordinal);
            for (int i = 0; i < existing.Count; i++)
            {
                JsonValue sk = existing[i];
                if (sk == null || sk.Kind != JsonKind.Object) continue;
                string skName = sk.GetString("name", "").Trim();
                string skId = sk.GetString("id", "").Trim();
                if (skName.Length > 0 && skId.Length > 0 && !idByName.ContainsKey(skName))
                    idByName[skName] = skId;
            }
            for (int i = 0; i < parsed.Count; i++)
            {
                string existingId;
                if (idByName.TryGetValue(parsed[i].Name, out existingId))
                    parsed[i].Id = existingId;
            }
        }

        static bool AreSkillsEqual(List<JsonValue> existing, List<ParsedHandbookSkill> parsed)
        {
            int curCount = existing != null ? existing.Count : 0;
            int nextCount = parsed != null ? parsed.Count : 0;
            if (curCount != nextCount) return false;
            for (int i = 0; i < curCount; i++)
            {
                JsonValue cur = existing[i];
                ParsedHandbookSkill nxt = parsed[i];
                if (cur == null || cur.Kind != JsonKind.Object || nxt == null) return false;
                if (!string.Equals(cur.GetString("name", "").Trim(), (nxt.Name ?? "").Trim(), StringComparison.Ordinal)) return false;
                if (!string.Equals(cur.GetString("when", "").Trim(), (nxt.When ?? "").Trim(), StringComparison.Ordinal)) return false;
                List<string> curSteps = cur.GetStringList("steps");
                if (curSteps.Count != nxt.Steps.Count) return false;
                for (int s = 0; s < curSteps.Count; s++)
                {
                    if (!string.Equals((curSteps[s] ?? "").Trim(), (nxt.Steps[s] ?? "").Trim(), StringComparison.Ordinal))
                        return false;
                }
            }
            return true;
        }

        static JsonValue BuildSkillsJsonArray(List<ParsedHandbookSkill> skills)
        {
            JsonValue arr = JsonValue.Array();
            if (skills == null) return arr;
            for (int i = 0; i < skills.Count; i++)
            {
                ParsedHandbookSkill sk = skills[i];
                if (sk == null || string.IsNullOrWhiteSpace(sk.Name)) continue;
                JsonValue stepsArr = JsonValue.Array();
                for (int s = 0; s < sk.Steps.Count; s++)
                    stepsArr.Add(JsonValue.FromString(sk.Steps[s]));
                arr.Add(JsonValue.Object()
                    .Set("id", string.IsNullOrEmpty(sk.Id) ? ("skl_" + Guid.NewGuid().ToString("N").Substring(0, 10)) : sk.Id)
                    .Set("name", sk.Name)
                    .Set("when", sk.When)
                    .Set("steps", stepsArr));
            }
            return arr;
        }

        static bool IsRoleHeading(string h)
        {
            return string.Equals(h, "Role", StringComparison.OrdinalIgnoreCase) || h.IndexOf("岗位定位", StringComparison.Ordinal) >= 0 ||
                   string.Equals(h, "职责", StringComparison.Ordinal) ||
                   string.Equals(h, "岗位职责", StringComparison.Ordinal);
        }

        static bool IsPersonaHeading(string h)
        {
            return string.Equals(h, "Instructions and tone", StringComparison.OrdinalIgnoreCase) || h.IndexOf("做事铁律", StringComparison.Ordinal) >= 0 ||
                   h.IndexOf("说话风格", StringComparison.Ordinal) >= 0 ||
                   string.Equals(h, "人设与规矩", StringComparison.Ordinal);
        }

        static bool IsMemoryHeading(string h)
        {
            return string.Equals(h, "Long-term memory", StringComparison.OrdinalIgnoreCase) || h.IndexOf("长期记忆", StringComparison.Ordinal) >= 0;
        }

        static bool IsSkillsHeading(string h)
        {
            return string.Equals(h, "Skills", StringComparison.OrdinalIgnoreCase) || h.IndexOf("掌握的做法", StringComparison.Ordinal) >= 0;
        }

        static bool IsGenericSectionHeading(string title)
        {
            string t = StripInlineMarkdown(title).Trim();
            string[] generic =
            {
                "Role", "Instructions and tone", "Skills", "Long-term memory",
                "角色定位", "岗位定位", "核心能力", "团队协作铁律", "成员档案", "控制积分消耗",
                "标准工作流", "工作流程", "工作步骤", "输出规范", "约束", "硬性约束",
                "做事铁律与说话风格", "掌握的做法", "长期记忆"
            };
            for (int i = 0; i < generic.Length; i++)
                if (t.StartsWith(generic[i], StringComparison.Ordinal)) return true;
            return false;
        }

        static string StripHtmlComments(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            StringBuilder sb = new StringBuilder(text.Length);
            int idx = 0;
            while (idx < text.Length)
            {
                int open = text.IndexOf("<!--", idx, StringComparison.Ordinal);
                if (open < 0)
                {
                    sb.Append(text, idx, text.Length - idx);
                    break;
                }
                if (open > idx) sb.Append(text, idx, open - idx);
                int close = text.IndexOf("-->", open + 4, StringComparison.Ordinal);
                if (close < 0) break;
                idx = close + 3;
            }
            return sb.ToString();
        }

        static void ExtractYamlFrontmatter(string raw, out Dictionary<string, string> meta, out string body)
        {
            meta = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            body = raw ?? "";
            if (string.IsNullOrEmpty(raw)) return;

            string norm = raw.Replace("\r\n", "\n").Replace('\r', '\n');
            string trimmedStart = norm.TrimStart('\n', ' ', '\t');
            if (!trimmedStart.StartsWith("---\n", StringComparison.Ordinal)) return;

            int endFence = trimmedStart.IndexOf("\n---\n", 4, StringComparison.Ordinal);
            int fenceLen = 5;
            if (endFence < 0 && trimmedStart.EndsWith("\n---", StringComparison.Ordinal))
            {
                endFence = trimmedStart.Length - 4;
                fenceLen = 4;
            }
            if (endFence < 0) return;

            string yamlBlock = trimmedStart.Substring(4, endFence - 4);
            body = trimmedStart.Substring(endFence + fenceLen);

            string currentParent = "";
            string[] lines = yamlBlock.Split('\n');
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;
                string trim = line.Trim();
                if (trim.StartsWith("#", StringComparison.Ordinal)) continue;

                bool indented = (line[0] == ' ' || line[0] == '\t');
                int colon = trim.IndexOf(':');
                if (colon <= 0) continue;

                string key = trim.Substring(0, colon).Trim();
                string val = UnquoteYamlValue(trim.Substring(colon + 1).Trim());

                if (!indented)
                {
                    if (val.Length == 0)
                    {
                        currentParent = key;
                    }
                    else
                    {
                        currentParent = "";
                        meta[key] = val;
                    }
                }
                else if (currentParent.Length > 0 && val.Length > 0)
                {
                    meta[currentParent + "." + key] = val;
                }
            }
        }

        static string UnquoteYamlValue(string v)
        {
            if (string.IsNullOrEmpty(v)) return "";
            if (v.Length >= 2 && ((v[0] == '"' && v[v.Length - 1] == '"') || (v[0] == '\'' && v[v.Length - 1] == '\'')))
                return v.Substring(1, v.Length - 2).Trim();
            return v;
        }

        static bool TryParseMarkdownHeading(string trimmedLine, out int level, out string title)
        {
            level = 0;
            title = "";
            if (string.IsNullOrEmpty(trimmedLine) || trimmedLine[0] != '#') return false;
            int n = 0;
            while (n < trimmedLine.Length && trimmedLine[n] == '#') n++;
            if (n < 1 || n > 6 || n >= trimmedLine.Length || (trimmedLine[n] != ' ' && trimmedLine[n] != '\t'))
                return false;
            level = n;
            title = trimmedLine.Substring(n).Trim();
            return title.Length > 0;
        }

        static string CleanBulletItem(string trimmedLine)
        {
            if (string.IsNullOrWhiteSpace(trimmedLine)) return "";
            string s = trimmedLine.Trim();
            if (s.StartsWith("- ", StringComparison.Ordinal) || s.StartsWith("* ", StringComparison.Ordinal) || s.StartsWith("• ", StringComparison.Ordinal))
                return s.Substring(2).Trim();
            int dot = s.IndexOf(". ", StringComparison.Ordinal);
            if (dot > 0 && dot <= 3)
            {
                bool allDigits = true;
                for (int i = 0; i < dot; i++)
                    if (s[i] < '0' || s[i] > '9') { allDigits = false; break; }
                if (allDigits) return s.Substring(dot + 2).Trim();
            }
            return s;
        }

        static string StripInlineMarkdown(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("**", "").Replace("__", "").Replace("`", "").Trim();
        }

        static string ClipText(string s, int maxLen)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Length <= maxLen ? s : s.Substring(0, maxLen).TrimEnd();
        }

        static string GetFirstNonEmpty(Dictionary<string, string> dict, params string[] keys)
        {
            if (dict == null || keys == null) return "";
            for (int i = 0; i < keys.Length; i++)
            {
                string v;
                if (dict.TryGetValue(keys[i], out v) && !string.IsNullOrWhiteSpace(v))
                    return v.Trim();
            }
            return "";
        }

        static bool ContainsCjk(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            for (int i = 0; i < s.Length; i++)
                if (s[i] >= 0x4E00 && s[i] <= 0x9FFF) return true;
            return false;
        }

        static bool IsMarkdownExtension(string path)
        {
            return !string.IsNullOrEmpty(path) &&
                   (path.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ||
                    path.EndsWith(".markdown", StringComparison.OrdinalIgnoreCase));
        }

        static bool IsDocOnlyMarkdownFile(string filePath)
        {
            string fn = Path.GetFileName(filePath) ?? "";
            return string.Equals(fn, "README.md", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fn, "CHANGELOG.md", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fn, "LICENSE.md", StringComparison.OrdinalIgnoreCase) ||
                   string.Equals(fn, "CONTRIBUTING.md", StringComparison.OrdinalIgnoreCase);
        }

        static List<string> DiscoverTeamMarkdownFiles(string folderPath, out string teamName, out string configuredLeadSlug)
        {
            teamName = Path.GetFileName(folderPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)) ?? "";
            configuredLeadSlug = "";

            try
            {
                string settingsFile = Path.Combine(folderPath, "settings.json");
                if (File.Exists(settingsFile))
                {
                    JsonValue st = JsonValue.Parse(StripUtf8Bom(File.ReadAllText(settingsFile, Encoding.UTF8)));
                    if (st != null)
                    {
                        string ag = st.GetString("agent", "").Trim();
                        if (ag.Length > 0) configuredLeadSlug = ag;
                    }
                }

                string pluginFile = Path.Combine(Path.Combine(folderPath, ".codebuddy-plugin"), "plugin.json");
                if (File.Exists(pluginFile))
                {
                    JsonValue pj = JsonValue.Parse(StripUtf8Bom(File.ReadAllText(pluginFile, Encoding.UTF8)));
                    if (pj != null)
                    {
                        JsonValue disp = pj.GetObject("displayName");
                        string zhTeam = disp != null ? disp.GetString("zh", "").Trim() : "";
                        if (zhTeam.Length == 0 && disp != null) zhTeam = disp.GetString("en", "").Trim();
                        if (zhTeam.Length == 0) zhTeam = pj.GetString("name", "").Trim();
                        if (zhTeam.Length > 0) teamName = zhTeam;

                        JsonValue ti = pj.GetObject("teamInfo");
                        string leadAg = ti != null ? ti.GetString("leadAgent", "").Trim() : "";
                        if (leadAg.Length == 0) leadAg = pj.GetString("agentName", "").Trim();
                        if (leadAg.Length > 0) configuredLeadSlug = leadAg;
                    }
                }
            }
            catch { }

            List<string> result = CollectAgentMdInDirectory(Path.Combine(folderPath, "agents"), false);
            if (result.Count > 0) return result;

            result = CollectAgentMdInDirectory(folderPath, false);
            if (result.Count > 0) return result;

            // Check 1 level deeper (in case user dropped a wrapper folder)
            try
            {
                string[] subDirs = Directory.GetDirectories(folderPath);
                Array.Sort(subDirs, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < subDirs.Length; i++)
                {
                    string subName = Path.GetFileName(subDirs[i]) ?? "";
                    if (subName.StartsWith(".", StringComparison.Ordinal)) continue;
                    List<string> subAgents = CollectAgentMdInDirectory(Path.Combine(subDirs[i], "agents"), false);
                    if (subAgents.Count > 0) return subAgents;
                    List<string> subDirect = CollectAgentMdInDirectory(subDirs[i], false);
                    if (subDirect.Count > 0) return subDirect;
                }
            }
            catch { }

            // Last resort: allow README.md if it's the sole Markdown file in the folder
            return CollectAgentMdInDirectory(folderPath, true);
        }

        static List<string> CollectAgentMdInDirectory(string dir, bool allowDocFiles)
        {
            List<string> list = new List<string>();
            if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return list;
            try
            {
                string[] files = Directory.GetFiles(dir, "*.md");
                Array.Sort(files, StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < files.Length; i++)
                {
                    if (!allowDocFiles && IsDocOnlyMarkdownFile(files[i])) continue;
                    list.Add(files[i]);
                }
            }
            catch { }
            return list;
        }

        static int PickLeadSpecIndex(List<MarkdownRoleSpec> specs, string configuredLeadSlug)
        {
            if (specs == null || specs.Count <= 1) return 0;

            if (!string.IsNullOrWhiteSpace(configuredLeadSlug))
            {
                string slug = configuredLeadSlug.Trim();
                if (slug.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                    slug = slug.Substring(0, slug.Length - 3);
                for (int i = 0; i < specs.Count; i++)
                {
                    if (string.Equals(specs[i].FileStem, slug, StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(specs[i].FrontName, slug, StringComparison.OrdinalIgnoreCase))
                        return i;
                }
            }

            for (int i = 0; i < specs.Count; i++)
            {
                string st = specs[i].FileStem;
                if (st.EndsWith("-lead", StringComparison.OrdinalIgnoreCase) ||
                    st.EndsWith("_lead", StringComparison.OrdinalIgnoreCase) ||
                    st.IndexOf("lead", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    st.IndexOf("leader", StringComparison.OrdinalIgnoreCase) >= 0 ||
                    st.IndexOf("主理", StringComparison.Ordinal) >= 0 ||
                    st.IndexOf("总管", StringComparison.Ordinal) >= 0 ||
                    st.IndexOf("队长", StringComparison.Ordinal) >= 0 ||
                    st.IndexOf("组长", StringComparison.Ordinal) >= 0 ||
                    st.IndexOf("负责人", StringComparison.Ordinal) >= 0)
                    return i;
            }

            for (int i = 0; i < specs.Count; i++)
                if (specs[i].LooksLikeLead) return i;

            return 0;
        }

        sealed class MdSectionBlock
        {
            public string Heading = "";
            public int Level;
            public readonly List<string> Lines = new List<string>();
        }

        static MarkdownRoleSpec ParseMarkdownRoleFile(string filePath)
        {
            string raw = DecodeTextBytesAuto(ReadFileWithRetry(filePath));
            MarkdownRoleSpec spec = new MarkdownRoleSpec
            {
                SourcePath = filePath,
                FileStem = Path.GetFileNameWithoutExtension(filePath) ?? "agent"
            };

            Dictionary<string, string> fm;
            string afterFm;
            ExtractYamlFrontmatter(raw, out fm, out afterFm);
            spec.FrontName = GetFirstNonEmpty(fm, "name");

            string cleanedBody = StripHtmlComments(afterFm).Trim();
            spec.RawBody = cleanedBody;

            string topTitle;
            List<string> preambleLines;
            List<MdSectionBlock> sections = SplitMarkdownSections(cleanedBody, out topTitle, out preambleLines);

            // 1. Extract Name
            string zhDisp = GetFirstNonEmpty(fm, "displayName.zh", "nameZh", "title");
            string rawFmName = GetFirstNonEmpty(fm, "name");
            string introIdentityName = ExtractBoldIdentityName(cleanedBody);

            if (!string.IsNullOrEmpty(zhDisp)) spec.Name = zhDisp;
            else if (!string.IsNullOrEmpty(rawFmName) && ContainsCjk(rawFmName)) spec.Name = rawFmName;
            else if (!string.IsNullOrEmpty(topTitle) && !IsGenericSectionHeading(topTitle)) spec.Name = StripInlineMarkdown(topTitle);
            else if (!string.IsNullOrEmpty(introIdentityName)) spec.Name = introIdentityName;
            else if (!string.IsNullOrEmpty(GetFirstNonEmpty(fm, "displayName.en"))) spec.Name = GetFirstNonEmpty(fm, "displayName.en");
            else if (!string.IsNullOrEmpty(rawFmName)) spec.Name = rawFmName;
            else spec.Name = spec.FileStem;
            spec.Name = ClipText(spec.Name.Trim(), 40);
            if (spec.Name.Length == 0) spec.Name = I18n.T("新专家", "New expert");

            // 2. Extract Role & Lead hint
            string roleCandidate = GetFirstNonEmpty(fm, "profession.zh", "role");
            string roleLocText = GetSectionPlainFirstSentence(sections, "岗位定位");
            if (string.IsNullOrEmpty(roleCandidate) && !string.IsNullOrEmpty(roleLocText))
                roleCandidate = roleLocText;
            if (string.IsNullOrEmpty(roleCandidate))
                roleCandidate = GetSectionPlainFirstSentence(sections, "角色定位");
            if (string.IsNullOrEmpty(roleCandidate) && preambleLines.Count > 0)
                roleCandidate = FirstCleanSentence(string.Join(" ", preambleLines.ToArray()));
            if (string.IsNullOrEmpty(roleCandidate))
                roleCandidate = FirstCleanSentence(GetFirstNonEmpty(fm, "profession.en", "description"));
            spec.Role = ClipText(string.IsNullOrWhiteSpace(roleCandidate) ? I18n.T("专业领域协作助手", "Specialist assistant") : roleCandidate, 80);

            string leadCheck = (spec.Name + " " + spec.Role + " " + GetFirstNonEmpty(fm, "description") + " " + GetSectionRawText(sections, "角色定位"));
            spec.LooksLikeLead =
                leadCheck.IndexOf("主理人", StringComparison.Ordinal) >= 0 ||
                leadCheck.IndexOf("总管", StringComparison.Ordinal) >= 0 ||
                leadCheck.IndexOf("团队负责人", StringComparison.Ordinal) >= 0 ||
                leadCheck.IndexOf("TeamCreate", StringComparison.Ordinal) >= 0 ||
                leadCheck.IndexOf("Lead of", StringComparison.OrdinalIgnoreCase) >= 0;

            // 3. Extract optional Handbook Memory sections (if importing a CapyCursor handbook .md)
            for (int i = 0; i < sections.Count; i++)
            {
                MdSectionBlock sec = sections[i];
                if (IsMemoryHeading(sec.Heading))
                {
                    spec.HasMemorySection = true;
                    ParseRawMemoryMarkdown(string.Join("\n", sec.Lines.ToArray()), spec.MemPreference, spec.MemContext, spec.MemFact);
                }
                else
                {
                    List<string> seg = MapMemorySegmentList(sec.Heading, spec.MemPreference, spec.MemContext, spec.MemFact);
                    if (seg != null)
                    {
                        spec.HasMemorySection = true;
                        for (int k = 0; k < sec.Lines.Count; k++)
                        {
                            string item = CleanBulletItem(sec.Lines[k]);
                            if (item.Length > 0 && !seg.Contains(item)) seg.Add(ClipText(item, 200));
                        }
                    }
                }
            }

            // 4. Extract structured Skills from workflow / capability / handbook skills sections
            ExtractSkillsFromSections(sections, spec.Name, spec.Skills);

            // 5. Distill Persona cleanly within HivePersonaMaxChars (3600 chars)
            spec.Persona = DistillPersonaFromSections(sections, preambleLines, GetFirstNonEmpty(fm, "description"));
            if (string.IsNullOrWhiteSpace(spec.Persona))
                spec.Persona = I18n.T("我是", "I’m ") + spec.Name + I18n.T("（", " (") + spec.Role + I18n.T("），按清晰的步骤和实事求是的口径完成工作。", "). I work step by step and check the facts.");

            return spec;
        }

        static List<MdSectionBlock> SplitMarkdownSections(string body, out string topH1, out List<string> preamble)
        {
            topH1 = "";
            preamble = new List<string>();
            List<MdSectionBlock> list = new List<MdSectionBlock>();
            if (string.IsNullOrEmpty(body)) return list;

            string[] lines = body.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
            MdSectionBlock current = null;
            bool inFence = false;

            for (int i = 0; i < lines.Length; i++)
            {
                string rawLine = lines[i];
                string trim = rawLine.Trim();
                if (trim.StartsWith("```", StringComparison.Ordinal))
                    inFence = !inFence;

                int lv;
                string title;
                if (!inFence && TryParseMarkdownHeading(trim, out lv, out title) && lv <= 2)
                {
                    if (lv == 1 && list.Count == 0 && current == null && topH1.Length == 0 && !IsGenericSectionHeading(title))
                    {
                        topH1 = title;
                        continue;
                    }
                    current = new MdSectionBlock { Heading = title, Level = lv };
                    list.Add(current);
                    continue;
                }

                if (current == null)
                {
                    if (trim.Length > 0 && trim != "---") preamble.Add(rawLine);
                }
                else
                {
                    current.Lines.Add(rawLine);
                }
            }
            return list;
        }

        static string ExtractBoldIdentityName(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] prefixes = { "你是**", "你是 **", "我是**", "我是 **" };
            for (int p = 0; p < prefixes.Length; p++)
            {
                int idx = text.IndexOf(prefixes[p], StringComparison.Ordinal);
                if (idx >= 0 && idx < 400)
                {
                    int start = idx + prefixes[p].Length;
                    int close = text.IndexOf("**", start, StringComparison.Ordinal);
                    if (close > start && close - start <= 24)
                        return text.Substring(start, close - start).Trim();
                }
            }
            return "";
        }

        static string GetSectionRawText(List<MdSectionBlock> sections, string headingKeyword)
        {
            for (int i = 0; i < sections.Count; i++)
                if (sections[i].Heading.IndexOf(headingKeyword, StringComparison.Ordinal) >= 0)
                    return string.Join("\n", sections[i].Lines.ToArray()).Trim();
            return "";
        }

        static string GetSectionPlainFirstSentence(List<MdSectionBlock> sections, string headingKeyword)
        {
            for (int i = 0; i < sections.Count; i++)
            {
                if (sections[i].Heading.IndexOf(headingKeyword, StringComparison.Ordinal) < 0) continue;
                for (int k = 0; k < sections[i].Lines.Count; k++)
                {
                    string ln = StripInlineMarkdown(sections[i].Lines[k]).Trim();
                    if (ln.Length == 0 || ln.StartsWith("|", StringComparison.Ordinal) || ln.StartsWith("#", StringComparison.Ordinal))
                        continue;
                    return FirstCleanSentence(ln);
                }
            }
            return "";
        }

        static string FirstCleanSentence(string s)
        {
            if (string.IsNullOrWhiteSpace(s)) return "";
            string clean = StripInlineMarkdown(s).Trim();
            char[] stops = { '。', '！', '？', '\n', '\r' };
            int cut = clean.IndexOfAny(stops);
            if (cut > 0) clean = clean.Substring(0, cut);
            if (clean.StartsWith("你是", StringComparison.Ordinal) && clean.IndexOf('，') > 0)
                clean = clean.Substring(clean.IndexOf('，') + 1).Trim();
            return ClipText(clean, 80);
        }

        static void ExtractSkillsFromSections(List<MdSectionBlock> sections, string ownerName, List<ParsedHandbookSkill> outSkills)
        {
            for (int i = 0; i < sections.Count && outSkills.Count < 8; i++)
            {
                MdSectionBlock sec = sections[i];
                string h = sec.Heading;

                if (IsSkillsHeading(h))
                {
                    ParseExportedHandbookSkills(sec.Lines, outSkills);
                    continue;
                }

                bool isWorkflow = h.IndexOf("工作流", StringComparison.Ordinal) >= 0 ||
                                  h.IndexOf("工作步骤", StringComparison.Ordinal) >= 0 ||
                                  h.IndexOf("执行步骤", StringComparison.Ordinal) >= 0 ||
                                  string.Equals(h, "流程", StringComparison.Ordinal);
                if (!isWorkflow) continue;

                // Pattern A: named workflow bullets like "- **W1 单店完整诊断**：查明白 → ..."
                int beforeCount = outSkills.Count;
                ParsedHandbookSkill activeNamed = null;
                for (int k = 0; k < sec.Lines.Count && outSkills.Count < 8; k++)
                {
                    string trim = sec.Lines[k].Trim();
                    if (trim.Length == 0) continue;

                    string boldTitle, restAfterBold;
                    if ((trim.StartsWith("- **", StringComparison.Ordinal) || trim.StartsWith("* **", StringComparison.Ordinal)) &&
                        TrySplitBoldLeadBullet(trim, out boldTitle, out restAfterBold))
                    {
                        activeNamed = new ParsedHandbookSkill
                        {
                            Id = "skl_" + Guid.NewGuid().ToString("N").Substring(0, 10),
                            Name = ClipText(boldTitle, 48),
                            When = I18n.T("需要执行「", "When working on “") + ClipText(boldTitle, 32) + I18n.T("」时", "”")
                        };
                        if (restAfterBold.Length > 0)
                            activeNamed.Steps.Add(ClipText(StripInlineMarkdown(restAfterBold), 220));
                        outSkills.Add(activeNamed);
                    }
                    else if (activeNamed != null)
                    {
                        string plain = StripInlineMarkdown(CleanBulletItem(trim));
                        if (plain.StartsWith("适用于", StringComparison.Ordinal) || plain.StartsWith("适用场景", StringComparison.Ordinal))
                            activeNamed.When = ClipText(plain, 120);
                        else if (plain.Length > 0 && activeNamed.Steps.Count < 8)
                            activeNamed.Steps.Add(ClipText(plain, 220));
                    }
                }

                if (outSkills.Count > beforeCount)
                {
                    for (int s = beforeCount; s < outSkills.Count; s++)
                        if (outSkills[s].Steps.Count == 0)
                            outSkills[s].Steps.Add(I18n.T("按「", "Follow the steps for “") + outSkills[s].Name + I18n.T("」规范逐步推进并核对产出", "” and verify the result."));
                    continue;
                }

                // Pattern B: sequential numbered/bulleted workflow steps
                List<string> seqSteps = new List<string>();
                for (int k = 0; k < sec.Lines.Count && seqSteps.Count < 10; k++)
                {
                    string trim = sec.Lines[k].Trim();
                    if (trim.Length == 0 || trim.StartsWith("```", StringComparison.Ordinal) || trim.StartsWith("#", StringComparison.Ordinal))
                        continue;
                    string item = StripInlineMarkdown(CleanBulletItem(trim));
                    if (item.Length > 0) seqSteps.Add(ClipText(item, 220));
                }
                if (seqSteps.Count > 0)
                {
                    ParsedHandbookSkill seqSkill = new ParsedHandbookSkill
                    {
                        Id = "skl_" + Guid.NewGuid().ToString("N").Substring(0, 10),
                        Name = ClipText(StripInlineMarkdown(h), 48),
                        When = I18n.T("处理", "For work assigned to ") + ownerName + I18n.T("负责的核心任务时按此流程执行", ", follow this workflow.")
                    };
                    seqSkill.Steps.AddRange(seqSteps);
                    outSkills.Add(seqSkill);
                }
            }
        }

        static void ParseExportedHandbookSkills(List<string> lines, List<ParsedHandbookSkill> outSkills, int maxSkills = 8)
        {
            ParsedHandbookSkill cur = null;
            // 到达条数上限后仍要读完最后一项的步骤。角色导入保留 8 项上限，守则同步兼容引擎的 20 项。
            for (int i = 0; i < lines.Count; i++)
            {
                string rawLine = lines[i] ?? "";
                string trim = rawLine.Trim();
                if (trim.Length == 0) continue;
                bool indented = rawLine.Length > 0 && (rawLine[0] == ' ' || rawLine[0] == '\t');
                if (outSkills.Count >= maxSkills && !indented &&
                    (trim.StartsWith("- ", StringComparison.Ordinal) || trim.StartsWith("* ", StringComparison.Ordinal))) break;
                string boldName, rest;
                if (!indented && (trim.StartsWith("- **", StringComparison.Ordinal) || trim.StartsWith("* **", StringComparison.Ordinal)) &&
                    TrySplitBoldLeadBullet(trim, out boldName, out rest))
                {
                    string when = I18n.T("遇到相关任务时按步骤执行", "Follow these steps for related tasks.");
                    string extraStep = "";
                    int wIdx = rest.IndexOf("适用时机：", StringComparison.Ordinal);
                    int wPrefixLen = 5;
                    if (wIdx < 0)
                    {
                        wIdx = rest.IndexOf("适用时机:", StringComparison.Ordinal);
                        wPrefixLen = 5;
                    }
                    if (wIdx >= 0)
                    {
                        string w = rest.Substring(wIdx + wPrefixLen).Trim();
                    // 去掉导出格式最外层的一对括号，保留用户条件中的括号。
                    if ((rest.StartsWith("（", StringComparison.Ordinal) && w.EndsWith("）", StringComparison.Ordinal)) ||
                        (rest.StartsWith("(", StringComparison.Ordinal) && w.EndsWith(")", StringComparison.Ordinal)))
                        w = w.Substring(0, w.Length - 1).TrimEnd();
                        if (w.Length > 0) when = ClipText(w, 120);
                    }
                    else if (rest.Length > 0)
                    {
                        if ((rest.StartsWith("（", StringComparison.Ordinal) && rest.EndsWith("）", StringComparison.Ordinal)) ||
                            (rest.StartsWith("(", StringComparison.Ordinal) && rest.EndsWith(")", StringComparison.Ordinal)))
                        {
                            string inner = rest.Substring(1, rest.Length - 2).Trim();
                            if (inner.Length > 0) when = ClipText(inner, 120);
                        }
                        else
                        {
                            extraStep = ClipText(StripInlineMarkdown(rest), 220);
                        }
                    }
                    cur = new ParsedHandbookSkill
                    {
                        Id = "skl_" + Guid.NewGuid().ToString("N").Substring(0, 10),
                        Name = ClipText(boldName, 48),
                        When = when
                    };
                    if (extraStep.Length > 0) cur.Steps.Add(extraStep);
                    outSkills.Add(cur);
                }
                else if (!indented && (trim.StartsWith("- ", StringComparison.Ordinal) || trim.StartsWith("* ", StringComparison.Ordinal)))
                {
                    string plainName = StripInlineMarkdown(trim.Substring(2).Trim());
                    if (plainName.Length > 0)
                    {
                        cur = new ParsedHandbookSkill
                        {
                            Id = "skl_" + Guid.NewGuid().ToString("N").Substring(0, 10),
                            Name = ClipText(plainName, 48),
                            When = I18n.T("遇到相关任务时按步骤执行", "Follow these steps for related tasks.")
                        };
                        outSkills.Add(cur);
                    }
                }
                else if (cur != null && cur.Steps.Count < 10)
                {
                    string step = StripInlineMarkdown(CleanBulletItem(trim));
                    if (step.Length > 0) cur.Steps.Add(ClipText(step, 220));
                }
            }
            for (int i = outSkills.Count - 1; i >= 0; i--)
                if (outSkills[i].Steps.Count == 0) outSkills[i].Steps.Add(I18n.T("按「", "Follow the steps for “") + outSkills[i].Name + I18n.T("」标准步骤执行", "”."));
        }

        static bool TrySplitBoldLeadBullet(string trimmed, out string boldTitle, out string remainder)
        {
            boldTitle = "";
            remainder = "";
            int open = trimmed.IndexOf("**", StringComparison.Ordinal);
            if (open < 0) return false;
            int close = trimmed.IndexOf("**", open + 2, StringComparison.Ordinal);
            if (close <= open + 2) return false;
            boldTitle = trimmed.Substring(open + 2, close - open - 2).Trim();
            remainder = trimmed.Substring(close + 2).Trim().TrimStart('：', ':', '-', '—', ' ');
            return boldTitle.Length > 0;
        }

        static string DistillPersonaFromSections(List<MdSectionBlock> sections, List<string> preamble, string fmDesc)
        {
            // Fast path: if exported CapyCursor handbook with explicit persona section
            for (int i = 0; i < sections.Count; i++)
            {
                if (IsPersonaHeading(sections[i].Heading))
                {
                    string direct = string.Join("\n", sections[i].Lines.ToArray()).Trim();
                    if (direct.Length > 0) return ClipOnLineBoundary(direct, HivePersonaMaxChars);
                }
            }

            // Priority order so crucial identity, team rules, constraints & output specs are NEVER truncated!
            List<MdSectionBlock> ordered = new List<MdSectionBlock>(sections.Count);
            bool[] used = new bool[sections.Count];
            string[] priorityKeywords = { "角色定位", "岗位定位", "团队协作", "铁律", "约束", "输出规范", "控制积分", "核心能力", "成员档案", "工作流" };

            for (int p = 0; p < priorityKeywords.Length; p++)
            {
                for (int i = 0; i < sections.Count; i++)
                {
                    if (used[i]) continue;
                    string h = sections[i].Heading;
                    if (IsMemoryHeading(h) || IsSkillsHeading(h) || MapMemorySegmentList(h, null, null, null) != null)
                    {
                        used[i] = true;
                        continue;
                    }
                    if (h.IndexOf(priorityKeywords[p], StringComparison.Ordinal) >= 0)
                    {
                        ordered.Add(sections[i]);
                        used[i] = true;
                    }
                }
            }
            for (int i = 0; i < sections.Count; i++)
            {
                if (used[i]) continue;
                string h = sections[i].Heading;
                if (IsMemoryHeading(h) || IsSkillsHeading(h)) continue;
                ordered.Add(sections[i]);
            }

            StringBuilder sb = new StringBuilder(Math.Min(HivePersonaMaxChars, 2048));
            if (preamble != null && preamble.Count > 0)
            {
                string pre = string.Join("\n", preamble.ToArray()).Trim();
                if (pre.Length > 0) sb.AppendLine(pre).AppendLine();
            }

            for (int i = 0; i < ordered.Count; i++)
            {
                string body = TrimTrailingRuleLines(string.Join("\n", ordered[i].Lines.ToArray()).Trim());
                if (body.Length == 0) continue;
                if (IsRoleHeading(ordered[i].Heading) && ordered.Count == 1)
                    continue;
                string block = "## " + ordered[i].Heading + "\n" + body;
                if (sb.Length + block.Length + 2 <= HivePersonaMaxChars)
                {
                    if (sb.Length > 0) sb.AppendLine();
                    sb.AppendLine(block);
                }
                else
                {
                    int remain = HivePersonaMaxChars - sb.Length - ("## " + ordered[i].Heading + "\n").Length - 4;
                    if (remain > 120)
                    {
                        if (sb.Length > 0) sb.AppendLine();
                        sb.Append("## ").Append(ordered[i].Heading).Append('\n');
                        sb.AppendLine(ClipOnLineBoundary(body, remain));
                    }
                    break;
                }
            }

            string res = sb.ToString().Trim();
            if (res.Length == 0 && !string.IsNullOrWhiteSpace(fmDesc))
                res = fmDesc.Trim();
            return ClipOnLineBoundary(res, HivePersonaMaxChars);
        }

        static string TrimTrailingRuleLines(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            string[] lines = text.Split('\n');
            int end = lines.Length - 1;
            while (end >= 0)
            {
                string t = lines[end].Trim();
                if (t.Length == 0 || t == "---" || (t.StartsWith("*由", StringComparison.Ordinal) && t.EndsWith("*", StringComparison.Ordinal)))
                    end--;
                else break;
            }
            if (end < 0) return "";
            return string.Join("\n", lines, 0, end + 1).Trim();
        }

        static string ClipOnLineBoundary(string text, int maxChars)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= maxChars) return text ?? "";
            int cut = text.LastIndexOf('\n', maxChars - 1);
            if (cut > maxChars / 2) return text.Substring(0, cut).TrimEnd();
            return text.Substring(0, maxChars).TrimEnd();
        }

        LeaderBotView CreateBotFromMarkdownSpecSync(MarkdownRoleSpec spec, bool isTeamLead, bool hideAsSpecialist)
        {
            JsonValue createPayload = JsonValue.Object()
                .Set("name", spec.Name)
                .Set("role", spec.Role)
                .Set("persona", spec.Persona);

            JsonValue created = InvokeSync("bot.create", createPayload, 15000);
            LeaderBotView bot = ParseBot(created);
            if (bot == null || string.IsNullOrEmpty(bot.Id))
                throw new Exception(I18n.T("创建角色「", "Creating “") + spec.Name + I18n.T("」未返回有效编号", "” returned an invalid ID."));

            JsonValue skillsArr = BuildSkillsJsonArray(spec.Skills);

            JsonValue patch = JsonValue.Object()
                .Set("persona", spec.Persona)
                .Set("skills", skillsArr)
                .Set("directorMode", isTeamLead);
            if (isTeamLead)
            {
                patch.Set("recruitmentPolicy", "ask_when_needed");
                patch.Set("sidebarHidden", false);
            }
            if (hideAsSpecialist)
            {
                patch.Set("sidebarHidden", true);
                patch.Set("rosterRole", "specialist");
            }

            JsonValue updated = InvokeSync("bot.update", JsonValue.Object().Set("id", bot.Id).Set("patch", patch), 15000);
            LeaderBotView updatedView = ParseBot(updated);
            if (updatedView != null && !string.IsNullOrEmpty(updatedView.Id)) bot = updatedView;

            if (spec.HasMemorySection)
            {
                JsonValue edit = PrepareMemoryEdit(bot.Id, JsonValue.Object(), spec.MemPreference, spec.MemContext, spec.MemFact);
                if (edit != null) InvokeSync("memory.set", edit, 12000);
            }

            // If original Markdown exceeded persona limit, save full reference copy in bot's isolated workspace uploads
            if (!string.IsNullOrEmpty(spec.RawBody) && spec.RawBody.Length > HivePersonaMaxChars)
            {
                try { WriteBytesToBotUploads(bot.Id, "role-reference-" + SanitizeFileName(spec.FileStem) + ".md", Encoding.UTF8.GetBytes(spec.RawBody)); }
                catch { }
            }

            return bot;
        }

        void CreateSectionForTeamSync(string desiredName, string leadBotId, List<string> specialistIds)
        {
            if (specialistIds == null || specialistIds.Count == 0 || string.IsNullOrEmpty(leadBotId)) return;

            HashSet<string> existingNames = new HashSet<string>(StringComparer.Ordinal);
            try
            {
                JsonValue doc = InvokeSync("sidebar.groups", JsonValue.Object(), 10000);
                List<JsonValue> groups = doc != null ? doc.GetArray("groups") : null;
                if (groups != null)
                {
                    for (int i = 0; i < groups.Count; i++)
                    {
                        string gn = groups[i] != null ? groups[i].GetString("name") : "";
                        if (!string.IsNullOrEmpty(gn)) existingNames.Add(gn);
                    }
                }
            }
            catch { }

            string cleanBase = CompactOneLine(desiredName, 16).Trim('…').Trim();
            if (cleanBase.Length == 0 || cleanBase == "未分组") cleanBase = I18n.T("专家协作团", "Expert team");
            if (cleanBase.Length > 16) cleanBase = cleanBase.Substring(0, 16).Trim();

            string finalGroupName = cleanBase;
            int suffix = 2;
            while (existingNames.Contains(finalGroupName))
            {
                string tag = " " + suffix;
                int maxPrefix = Math.Max(1, 20 - tag.Length);
                string prefix = cleanBase.Length > maxPrefix ? cleanBase.Substring(0, maxPrefix).Trim() : cleanBase;
                finalGroupName = prefix + tag;
                suffix++;
            }

            JsonValue createdDoc = InvokeSync("sidebar.createGroup",
                JsonValue.Object()
                    .Set("name", finalGroupName)
                    .Set("memberId", specialistIds[0])
                    .Set("leadId", leadBotId),
                15000);

            string sectionId = "";
            List<JsonValue> nextGroups = createdDoc != null ? createdDoc.GetArray("groups") : null;
            if (nextGroups != null)
            {
                for (int i = nextGroups.Count - 1; i >= 0; i--)
                {
                    JsonValue g = nextGroups[i];
                    if (g != null && string.Equals(g.GetString("name"), finalGroupName, StringComparison.Ordinal))
                    {
                        sectionId = g.GetString("id");
                        break;
                    }
                }
            }

            if (!string.IsNullOrEmpty(sectionId))
            {
                for (int i = 1; i < specialistIds.Count; i++)
                {
                    InvokeSync("sidebar.moveMember",
                        JsonValue.Object().Set("id", specialistIds[i]).Set("groupId", sectionId), 10000);
                }
            }
        }

        List<string> RemoveOwnedHiddenTeamMembersSync(string leadBotId)
        {
            List<string> removedIds = new List<string>();
            try
            {
                JsonValue doc = InvokeSync("sidebar.groups", JsonValue.Object(), 10000);
                List<JsonValue> groups = doc != null ? doc.GetArray("groups") : null;
                if (groups == null) return removedIds;

                for (int i = 0; i < groups.Count; i++)
                {
                    JsonValue g = groups[i];
                    if (g == null || !string.Equals(g.GetString("leadId"), leadBotId, StringComparison.Ordinal))
                        continue;

                    string gid = g.GetString("id");
                    List<string> memberIds = g.GetStringList("memberIds");
                    bool hasVisibleOther = false;

                    for (int m = 0; m < memberIds.Count; m++)
                    {
                        string mid = memberIds[m];
                        if (string.IsNullOrEmpty(mid) || string.Equals(mid, leadBotId, StringComparison.Ordinal))
                            continue;

                        bool isHiddenSpec = false;
                        lock (stateLock)
                        {
                            if (!string.IsNullOrEmpty(secretaryBotId) && string.Equals(mid, secretaryBotId, StringComparison.Ordinal))
                                isHiddenSpec = false;
                            else
                            {
                                LeaderBotView bv;
                                if (allBots.TryGetValue(mid, out bv) && bv != null)
                                    isHiddenSpec = bv.IsSidebarHidden;
                            }
                        }

                        if (isHiddenSpec)
                        {
                            try
                            {
                                InvokeSync("bot.remove", JsonValue.Object().Set("id", mid), 12000);
                                removedIds.Add(mid);
                            }
                            catch { }
                        }
                        else
                        {
                            hasVisibleOther = true;
                        }
                    }

                    if (!hasVisibleOther && !string.IsNullOrEmpty(gid))
                    {
                        try { InvokeSync("sidebar.removeGroup", JsonValue.Object().Set("id", gid), 10000); } catch { }
                    }
                }
            }
            catch { }
            return removedIds;
        }

        void RemoveBotConvMappingsLocked(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return;
            botToConv.Remove(botId);
            List<string> staleCids = null;
            foreach (KeyValuePair<string, string> kv in convToBot)
            {
                if (string.Equals(kv.Value, botId, StringComparison.Ordinal))
                {
                    if (staleCids == null) staleCids = new List<string>();
                    staleCids.Add(kv.Key);
                }
            }
            if (staleCids != null)
            {
                foreach (string id in staleCids)
                {
                    convToBot.Remove(id);
                    knownChats.Remove(id);
                }
            }
        }

        // ── Sync Bundle Helpers for PetEggCodec ───────────────────────────────

        public string ExportBotBundleSync(string botId)
        {
            if (!ready) throw new Exception(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."));
            string bid = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();
            if (string.IsNullOrEmpty(bid)) throw new Exception(I18n.T("未指定要导出的桌宠总管", "Choose an assistant to export."));

            JsonValue res = InvokeSync("export.bot", JsonValue.Object().Set("botId", bid), 25000);
            string payload = res != null ? res.GetString("payload") : "";
            if (string.IsNullOrWhiteSpace(payload)) throw new Exception(I18n.T("导出同事资料包返回为空", "The assistant export is empty."));
            return payload;
        }

        public JsonValue InspectBundleSync(string payloadJson)
        {
            if (!ready) throw new Exception(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."));
            if (string.IsNullOrWhiteSpace(payloadJson)) throw new Exception(I18n.T("资料包内容为空", "This package is empty."));
            return InvokeSync("import.inspect", JsonValue.Object().Set("payload", payloadJson), 15000);
        }

        public JsonValue ImportBundleSync(string payloadJson) { return ImportBundleSync(payloadJson, true); }

        public JsonValue ImportBundleSync(string payloadJson, bool acceptExpanded)
        {
            if (!ready) throw new Exception(I18n.T("后台私人助理引擎尚未就绪", "The local assistant isn’t ready yet."));
            if (string.IsNullOrWhiteSpace(payloadJson)) throw new Exception(I18n.T("资料包内容为空", "This package is empty."));

            JsonValue res = InvokeSync("import.bundle",
                JsonValue.Object().Set("payload", payloadJson).Set("acceptExpanded", acceptExpanded), 30000);
            BootstrapFromEngine();

            string importedBotId = res != null ? res.GetString("botId") : "";
            if (!string.IsNullOrEmpty(importedBotId))
                try { EnsureConversationForBot(importedBotId); } catch { }
            return res;
        }

        readonly object modelSyncLock = new object();

        internal void DisconnectModelAsync(int providerIndex, Action<bool, string> onDone)
        {
            RunBoolAsync(true, I18n.T("本地引擎尚未就绪", "The local engine isn’t ready."), delegate
            {
                lock (modelSyncLock)
                {
                    InvokeSync("settings.update", JsonValue.Object().Set("patch",
                        JsonValue.Object().Set("model", JsonValue.Object().Set("provider", "mock"))), 12000);
                    InvokeSync("settings.clearApiKey", JsonValue.Object().Set("provider", MapProvider(providerIndex)), 12000);
                    lock (stateLock) { lastSyncedSettings = null; }
                    BootstrapFromEngine();
                    if (!demoMode) throw new Exception(I18n.T("未能重新进入演示模式", "Couldn’t restore demo mode."));
                    return I18n.T("已断开模型连接", "Model disconnected");
                }
            }, onDone);
        }

        public void SyncSettingsFromPetAsync(UserSettings s, Action<bool, string> onDone, bool restoring = false)
        {
            if (s == null)
            {
                SafeInvoke(onDone, false, I18n.T("模型配置为空", "Missing model settings."));
                return;
            }
            SyncedSettingsSnapshot snap = new SyncedSettingsSnapshot
            {
                AiProviderIndex = s.AiProviderIndex,
                AiBaseUrl = s.AiBaseUrl ?? "",
                AiModel = s.AiModel ?? "",
                AiApiKey = s.AiApiKey ?? ""
            };
            if (!ready)
            {
                SafeInvoke(onDone, false, I18n.T("助理引擎尚未就绪", "The assistant isn’t ready yet."));
                return;
            }
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string msg;
                    lock (modelSyncLock)
                    {
                        SyncedSettingsSnapshot prior;
                        lock (stateLock) { prior = lastSyncedSettings; }
                        // 兼容平台共用一个密钥槽。启动时有歧义则暂停连接，不能替用户清掉旧密钥。
                        if (restoring && string.IsNullOrWhiteSpace(snap.AiApiKey) &&
                            IsLocalModel(snap.AiProviderIndex, snap.AiBaseUrl) && (!engineUsesKeylessLocal || s.ModelKeyLocked))
                        {
                            InvokeSync("settings.update", JsonValue.Object().Set("patch",
                                JsonValue.Object().Set("model", JsonValue.Object().Set("provider", "mock"))), 12000);
                            BootstrapFromEngine();
                            throw new Exception(I18n.T("本机密钥状态不一致，已保留原密钥。请到偏好设置核对后重新启用。", "Your original API key is safe. Check your model settings before enabling it again."));
                        }
                        try
                        {
                            msg = SyncSettingsCoreSync(snap.AiProviderIndex, snap.AiBaseUrl, snap.AiModel, snap.AiApiKey, restoring);
                            lock (stateLock) { lastSyncedSettings = snap; }
                        }
                        catch
                        {
                            if (prior != null) TryReapplyLastSyncedSettingsSync();
                            throw;
                        }
                    }
                    SafeInvoke(onDone, true, msg);
                }
                catch (Exception ex)
                {
                    SafeInvoke(onDone, false, ex.Message);
                }
            });
        }

        string SyncSettingsCoreSync(int providerIndex, string rawBaseUrl, string rawModel, string rawApiKey, bool restoring)
        {
            string hiveProvider = MapProvider(providerIndex);
            string baseUrlInput = rawBaseUrl;
            if (providerIndex == 5 && string.IsNullOrWhiteSpace(baseUrlInput))
                baseUrlInput = "http://localhost:11434/v1";
            string cleanUrl = NormalizeBaseUrlForHive(baseUrlInput, hiveProvider);
            string cleanModel = (rawModel ?? "").Trim();
            string cleanKey = (rawApiKey ?? "").Trim();
            bool isKeylessLocal = string.Equals(hiveProvider, "custom", StringComparison.OrdinalIgnoreCase) && IsLocalhostUrl(cleanUrl);

            JsonValue modelPatch = JsonValue.Object().Set("provider", hiveProvider).Set("baseUrl", cleanUrl);
            if (!string.IsNullOrEmpty(cleanModel)) modelPatch.Set("defaultModel", cleanModel);

            if (isKeylessLocal && cleanKey.Length == 0)
            {
                if (restoring && !engineUsesKeylessLocal) throw new Exception(I18n.T("需要重新核对本机模型", "Verify the local model again."));
                if (!restoring && !engineUsesKeylessLocal)
                    InvokeSync("settings.clearApiKey", JsonValue.Object().Set("provider", hiveProvider), 12000);
            }
            JsonValue setObj = InvokeSync("settings.update", JsonValue.Object().Set("patch", JsonValue.Object().Set("model", modelPatch)), 12000);
            if (!string.IsNullOrEmpty(cleanKey))
            {
                JsonValue keyRes = InvokeSync("settings.setApiKey", JsonValue.Object().Set("apiKey", cleanKey).Set("provider", hiveProvider), 12000);
                if (keyRes != null && !keyRes.GetBool("saved", true))
                    throw new Exception(I18n.T("密钥格式不被当前模型平台接受，请核对后重试", "The provider rejected the API key format. Check it and try again."));
                BootstrapFromEngine();
            }
            else if (!isKeylessLocal)
            {
                InvokeSync("settings.clearApiKey", JsonValue.Object().Set("provider", hiveProvider), 12000);
                BootstrapFromEngine();
            }
            else
            {
                if (setObj != null && setObj.Get("hasApiKey") != null)
                    ApplySettingsState(setObj);
                else
                    BootstrapFromEngine();
            }
            return demoMode ? I18n.T("已同步（当前为演示模式）", "Synced in demo mode") : I18n.T("已同步到私人助理大脑", "Synced with the assistant");
        }

        internal static bool IsLocalModel(int provider, string url)
        {
            return provider >= 5 && ((provider == 5 && string.IsNullOrWhiteSpace(url)) || IsLocalhostUrl(url));
        }

        internal static bool IsLocalhostUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            Uri uri;
            if (!Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri) || uri == null)
                return false;
            string host = (uri.Host ?? "").Trim().ToLowerInvariant();
            return host == "localhost" || host == "127.0.0.1" || host == "::1" || host == "[::1]";
        }

        static string MapProvider(int idx)
        {
            if (idx == 0) return "deepseek";
            if (idx == 1) return "qwen";
            if (idx == 2) return "doubao";
            return "custom";
        }

        static string NormalizeBaseUrlForHive(string url, string hiveProvider)
        {
            string u = (url ?? "").Trim().TrimEnd('/');
            if (hiveProvider == "deepseek" && u.EndsWith("/v1", StringComparison.OrdinalIgnoreCase))
                u = u.Substring(0, u.Length - 3);
            return u;
        }

        public void OpenFullWorkbench()
        {
            if (!ready || string.IsNullOrEmpty(baseUrl)) return;
            try
            {
                string browser = FindBrowserAppExe();
                if (!string.IsNullOrEmpty(browser))
                {
                    string profileDir = Path.Combine(DataDir, "workbench-ui-profile");
                    Directory.CreateDirectory(profileDir);
                    Process.Start(new ProcessStartInfo
                    {
                        FileName = browser,
                        Arguments = string.Format("--app=\"{0}\" --user-data-dir=\"{1}\" --window-size=1220,820", baseUrl, profileDir),
                        UseShellExecute = false
                    });
                    return;
                }
                Process.Start(new ProcessStartInfo { FileName = baseUrl, UseShellExecute = true });
            }
            catch { }
        }

        public void OpenDataFolder()
        {
            try
            {
                Directory.CreateDirectory(DataDir);
                Process.Start(new ProcessStartInfo { FileName = "explorer.exe", Arguments = "\"" + DataDir + "\"", UseShellExecute = true });
            }
            catch { }
        }

        public void OpenWorkspaceArtifact(string relPath) { OpenWorkspaceArtifact(activeBotId, relPath); }

        public void OpenWorkspaceArtifact(string botId, string relPath)
        {
            if (string.IsNullOrWhiteSpace(relPath)) return;
            string cleanPath = relPath.Trim();
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (Path.IsPathRooted(cleanPath) && (File.Exists(cleanPath) || Directory.Exists(cleanPath)))
                    {
                        Process.Start(new ProcessStartInfo { FileName = cleanPath, UseShellExecute = true });
                        return;
                    }
                    if (!ready) return;
                    string targetBot = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();
                    string cid = "";
                    lock (stateLock)
                    {
                        if (!string.IsNullOrEmpty(targetBot)) botToConv.TryGetValue(targetBot, out cid);
                        if (string.IsNullOrEmpty(cid)) cid = activeConversationId;
                    }
                    InvokeSync("system.openPath",
                        JsonValue.Object().Set("botId", targetBot).Set("conversationId", cid).Set("path", cleanPath), 10000);
                }
                catch { }
            });
        }

        static string FindBrowserAppExe()
        {
            string pf86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates =
            {
                Path.Combine(pf86, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Microsoft\Edge\Application\msedge.exe"),
                Path.Combine(pf, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(pf86, @"Google\Chrome\Application\chrome.exe"),
                Path.Combine(local, @"Google\Chrome\Application\chrome.exe")
            };
            for (int i = 0; i < candidates.Length; i++)
                if (File.Exists(candidates[i])) return candidates[i];
            return null;
        }

        // ── Conversation & File Helpers ───────────────────────────────────────

        void RegisterConvLocked(string botId, string convId, bool overwriteBotMap, bool allowPrimaryMap)
        {
            if (string.IsNullOrEmpty(botId) || string.IsNullOrEmpty(convId)) return;
            convToBot[convId] = botId;
            if (allowPrimaryMap && (overwriteBotMap || !botToConv.ContainsKey(botId)))
            {
                botToConv[botId] = convId;
                LeaderBotView bot;
                if (allBots.TryGetValue(botId, out bot) && bot != null)
                    bot.ConversationId = convId;
            }
        }

        string EnsureConversationForBot(string botId)
        {
            string bid = string.IsNullOrWhiteSpace(botId) ? activeBotId : botId.Trim();
            if (!string.IsNullOrEmpty(bid))
            {
                lock (stateLock)
                {
                    string existing;
                    if (botToConv.TryGetValue(bid, out existing) && !string.IsNullOrEmpty(existing))
                        return existing;
                }
            }
            return CreateConversationForBotSync(bid);
        }

        string EnsureConversationForSpecificBotSync(string botId)
        {
            if (string.IsNullOrWhiteSpace(botId)) throw new Exception(I18n.T("未指定领导编号", "Missing lead ID."));
            string bid = botId.Trim();
            lock (stateLock)
            {
                string existing;
                if (botToConv.TryGetValue(bid, out existing) && !string.IsNullOrEmpty(existing))
                    return existing;
                LeaderBotView b;
                if (allBots.TryGetValue(bid, out b) && b != null && !string.IsNullOrEmpty(b.ConversationId))
                {
                    RegisterConvLocked(bid, b.ConversationId, true, true);
                    return b.ConversationId;
                }
            }
            return CreateConversationForBotSync(bid, I18n.T("新对话", "New chat"));
        }

        string CreateConversationForBotSync(string botId) { return CreateConversationForBotSync(botId, null); }

        string CreateConversationForBotSync(string botId, string title)
        {
            JsonValue payload = JsonValue.Object();
            if (!string.IsNullOrWhiteSpace(botId)) payload.Set("botId", botId.Trim());
            if (!string.IsNullOrWhiteSpace(title)) payload.Set("title", title.Trim());
            JsonValue created = InvokeSync("conversation.create", payload, 10000);
            string cid = created != null ? created.GetString("id") : "";
            string realBot = created != null ? created.GetString("botId", botId) : botId;
            if (!string.IsNullOrWhiteSpace(botId) && !string.IsNullOrEmpty(realBot) &&
                !string.Equals(realBot, botId.Trim(), StringComparison.Ordinal))
                throw new Exception(I18n.T("新建会话归属与指定领导不匹配", "This new chat belongs to a different assistant."));
            lock (stateLock)
            {
                if (created != null) RememberChatLocked(created);
                RegisterConvLocked(realBot, cid, true, true);
            }
            return cid;
        }

        sealed class PreparedFilesBatch
        {
            public readonly JsonValue Attachments = JsonValue.Array();
            public readonly List<string> FolderNotes = new List<string>();
            public readonly List<string> WorkspaceCopyNotes = new List<string>();
            public int AcceptedCount;
        }

        PreparedFilesBatch PrepareFilesForMessageSync(string botId, string cid, string[] paths, MessageDispatch dispatch)
        {
            PreparedFilesBatch batch = new PreparedFilesBatch();
            if (paths == null || paths.Length == 0) return batch;
            if (paths.Length > 8) throw new IOException(I18n.T("一次最多添加 8 项，请分次发送", "Attach up to 8 items per message."));
            List<FileInfo> valid = new List<FileInfo>();
            foreach (string rawPath in paths)
            {
                if (dispatch != null) dispatch.CheckPending();
                string path = (rawPath ?? "").Trim();
                if (Directory.Exists(path))
                {
                    batch.FolderNotes.Add(BuildSafeFolderListingNote(path, 40));
                    batch.AcceptedCount++;
                    continue;
                }
                if (!File.Exists(path)) throw new IOException(I18n.T("找不到文件 ", "File not found — ") + Path.GetFileName(path) + I18n.T("，请移除或重新选择", ". Remove or reselect it."));
                FileInfo file = new FileInfo(path);
                if (file.Length <= 0) throw new IOException(I18n.T("「", "“") + file.Name + I18n.T("」是空文件", "” is empty."));
                if (file.Length > MaxDropFileBytes) throw new IOException(I18n.T("「", "“") + file.Name + I18n.T("」超过 20 MB 上限", "” exceeds 20 MB."));
                // 所有附件都能打开后才开始交给本机引擎，避免后面的文件被锁住时留下部分资料。
                using (FileStream check = OpenAttachmentForRead(path, file.Name)) CheckAttachmentSize(check, file.Length);
                valid.Add(file);
            }
            foreach (FileInfo fi in valid)
            {
                if (dispatch != null) dispatch.CheckPending();
                string path = fi.FullName;
                JsonValue inlineAtt;
                string relWsPath = UploadOrCopyFileForBotSync(botId, cid, path, fi.Name, fi.Length, out inlineAtt);
                if (string.IsNullOrWhiteSpace(relWsPath)) throw new IOException(I18n.T("未能确认文件「", "Couldn’t verify “") + fi.Name + I18n.T("」，消息未发送", "”. Your message wasn’t sent."));
                if (inlineAtt != null) { batch.Attachments.Add(inlineAtt); batch.AcceptedCount++; }
                else if (!string.IsNullOrEmpty(relWsPath))
                {
                    batch.WorkspaceCopyNotes.Add("• " + fi.Name + I18n.T("（已安全复制到工作区 ", " (copied to ") + relWsPath + I18n.T("，可用 workspace_read 查看）", ", available via workspace_read)"));
                    batch.AcceptedCount++;
                }
            }
            return batch;
        }

        JsonValue UploadInlineBytesSync(string convId, string fileName, byte[] bytes, int timeoutMs)
        {
            return InvokeSync("file.upload",
                JsonValue.Object()
                    .Set("conversationId", convId)
                    .Set("name", fileName)
                    .Set("base64", Convert.ToBase64String(bytes)),
                timeoutMs);
        }

        string UploadOrCopyFileForBotSync(string botId, string convId, string srcPath, string fileName, long fileLen, out JsonValue inlineAtt)
        {
            inlineAtt = null;
            byte[] bytes;
            using (FileStream src = OpenAttachmentForRead(srcPath, fileName))
            {
                CheckAttachmentSize(src, fileLen);
                if (fileLen > MaxInlineUploadBytes || string.IsNullOrEmpty(convId))
                    return CopyReadOnlyToBotUploads(botId, src, fileName, fileLen);
                // 只读已核对的长度，文件在此期间增长也不会无上限地占用内存。
                using (BinaryReader reader = new BinaryReader(src))
                {
                    bytes = reader.ReadBytes((int)fileLen);
                    if (bytes.Length != fileLen) throw new IOException(I18n.T("文件已变化，请重新选择附件", "The file changed. Select it again."));
                    CheckAttachmentSize(src, fileLen);
                }
            }
            inlineAtt = UploadInlineBytesSync(convId, fileName, bytes, 30000);
            return inlineAtt != null ? inlineAtt.GetString("path") : "";
        }

        static FileStream OpenAttachmentForRead(string path, string name)
        {
            try { return new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite); }
            catch (UnauthorizedAccessException ex) { throw new IOException(I18n.T("无法读取「", "Can’t read “") + name + I18n.T("」，请检查文件权限", "”. Check file permissions."), ex); }
            catch (IOException ex) { throw new IOException(I18n.T("打不开「", "Can’t open “") + name + I18n.T("」，请检查是否被占用或已移走", "”. The file may be in use or moved."), ex); }
        }

        static void CheckAttachmentSize(FileStream file, long expected)
        {
            if (file.Length != expected || expected <= 0 || expected > MaxDropFileBytes)
                throw new IOException(I18n.T("文件大小已变化，请重新选择附件", "The file size changed. Select it again."));
        }

        static string SanitizeSegment(string seg)
        {
            if (string.IsNullOrEmpty(seg)) return "_";
            StringBuilder sb = new StringBuilder(seg.Length);
            for (int i = 0; i < seg.Length; i++)
            {
                char c = seg[i];
                sb.Append(((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '.' || c == '-') ? c : '_');
            }
            string r = sb.ToString();
            if (r.Length == 0 || r == "." || r == "..") return "_";
            return r.Length > 120 ? r.Substring(0, 120) : r;
        }

        static readonly char[] InvalidFileNameChars = Path.GetInvalidFileNameChars();

        static string SanitizeFileName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "file";
            StringBuilder sb = new StringBuilder(name.Length);
            for (int i = 0; i < name.Length; i++)
            {
                char c = name[i];
                bool bad = c == '/' || c == '\\' || Array.IndexOf(InvalidFileNameChars, c) >= 0;
                sb.Append(bad ? '_' : c);
            }
            string cleaned = sb.ToString().Trim();
            if (cleaned.Length == 0) return "file";
            return cleaned.Length > 80 ? cleaned.Substring(0, 80) : cleaned;
        }

        string EnsureBotUploadsDir(string botId)
        {
            string dir = Path.Combine(Path.Combine(Path.Combine(DataDir, "workspaces"), SanitizeSegment(botId)), "uploads");
            Directory.CreateDirectory(dir);
            return dir;
        }

        string CopyReadOnlyToBotUploads(string botId, FileStream src, string fileName, long expected)
        {
            string uniqueName = "drop-" + Guid.NewGuid().ToString("N").Substring(0, 8) + "-" + SanitizeFileName(fileName);
            string destPath = Path.Combine(EnsureBotUploadsDir(botId), uniqueName);
            bool created = false;
            try
            {
                using (FileStream dst = new FileStream(destPath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    created = true;
                    byte[] buffer = new byte[81920];
                    long left = expected;
                    while (left > 0)
                    {
                        int n = src.Read(buffer, 0, (int)Math.Min(buffer.Length, left));
                        if (n == 0) throw new IOException(I18n.T("文件已变化，请重新选择附件", "The file changed. Select it again."));
                        dst.Write(buffer, 0, n);
                        left -= n;
                    }
                    CheckAttachmentSize(src, expected);
                }
                return "uploads/" + uniqueName;
            }
            catch
            {
                if (created) try { File.Delete(destPath); } catch { }
                throw;
            }
        }

        string WriteBytesToBotUploads(string botId, string fileName, byte[] data)
        {
            string safeName = SanitizeFileName(fileName);
            File.WriteAllBytes(Path.Combine(EnsureBotUploadsDir(botId), safeName), data);
            return "uploads/" + safeName;
        }

        static void AppendSectionLines(StringBuilder sb, string header, List<string> lines)
        {
            if (lines.Count == 0) return;
            sb.AppendLine();
            sb.AppendLine();
            sb.AppendLine(header);
            for (int i = 0; i < lines.Count; i++) sb.AppendLine(lines[i]);
        }

        internal static string BuildSafeFolderListingNote(string dirPath, int maxItems)
        {
            try
            {
                string folderName = Path.GetFileName(dirPath.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                if (string.IsNullOrEmpty(folderName)) folderName = I18n.T("所选目录", "Folder");
                // 扫描一次，只保留展示需要的前几项，保持目录优先、同类按名称排序。
                maxItems = Math.Max(0, Math.Min(40, maxItems));
                List<FileSystemInfo> first = new List<FileSystemInfo>(maxItems);
                IComparer<FileSystemInfo> order = Comparer<FileSystemInfo>.Create(delegate(FileSystemInfo a, FileSystemInfo b)
                {
                    if ((a is DirectoryInfo) != (b is DirectoryInfo)) return a is DirectoryInfo ? -1 : 1;
                    return StringComparer.OrdinalIgnoreCase.Compare(a.Name, b.Name);
                });
                int total = 0;
                foreach (FileSystemInfo item in new DirectoryInfo(dirPath).EnumerateFileSystemInfos())
                {
                    total++;
                    int position = first.BinarySearch(item, order);
                    if (position < 0) position = ~position;
                    if (position >= maxItems) continue;
                    if (first.Count == maxItems) first.RemoveAt(maxItems - 1);
                    first.Insert(position, item);
                }
                StringBuilder sb = new StringBuilder();
                sb.AppendLine(I18n.T("文件夹「", "Folder “") + folderName + I18n.T("」（顶层共 ", "” (top-level items — ") + total + I18n.T(" 项）：", ")"));
                foreach (FileSystemInfo item in first)
                {
                    FileInfo file = item as FileInfo;
                    if (file == null) { sb.AppendLine(I18n.T("  - [文件夹] ", "  - [Folder] ") + item.Name); continue; }
                    string size;
                    try { size = FormatByteSize(file.Length); } catch { size = I18n.T("大小未知", "Unknown size"); }
                    sb.AppendLine("  - " + file.Name + " (" + size + ")");
                }
                if (total > first.Count) sb.AppendLine(I18n.T("  … 还有 ", "  … ") + (total - first.Count) + I18n.T(" 项未展开", total - first.Count == 1 ? " more entry omitted" : " more entries omitted"));
                return sb.ToString().TrimEnd();
            }
            catch (Exception ex) { throw new IOException(I18n.T("无法读取所选文件夹，消息未发送", "Can’t read this folder. Your message wasn’t sent."), ex); }
        }

        internal static string FormatByteSize(long bytes)
        {
            if (bytes < 1024) return bytes + " B";
            if (bytes < 1024 * 1024) return string.Format("{0:0.0} KB", bytes / 1024.0);
            return string.Format("{0:0.0} MB", bytes / (1024.0 * 1024.0));
        }

        static string CompactOneLine(string text, int maxLen)
        {
            if (string.IsNullOrWhiteSpace(text)) return "";
            StringBuilder sb = new StringBuilder(Math.Min(text.Length, maxLen + 8));
            bool prevSpace = false;
            for (int i = 0; i < text.Length && sb.Length < maxLen; i++)
            {
                char c = text[i];
                if (c == '\r' || c == '\n' || c == '\t' || c == ' ')
                {
                    if (!prevSpace && sb.Length > 0) sb.Append(' ');
                    prevSpace = true;
                }
                else { sb.Append(c); prevSpace = false; }
            }
            string s = sb.ToString().Trim();
            return (text.Trim().Length > maxLen && s.Length > 0) ? (s + "…") : s;
        }

        void AppendMemoryContextLineSync(string botId, string newLine)
        {
            if (string.IsNullOrWhiteSpace(newLine)) return;
            string trimmed = newLine.Length > 195 ? newLine.Substring(0, 195) : newLine;
            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    JsonValue mem = InvokeSync("memory.get", JsonValue.Object().Set("botId", botId), 10000);
                    string hash = mem != null ? mem.GetString("contentHash") : "";
                    List<string> ctxLines = new List<string>();
                    List<JsonValue> segs = mem != null ? mem.GetArray("segments") : null;
                    if (segs != null)
                    {
                        for (int i = 0; i < segs.Count; i++)
                        {
                            if (segs[i] != null && segs[i].GetString("key") == "context")
                            {
                                ctxLines = segs[i].GetStringList("lines");
                                break;
                            }
                        }
                    }

                    if (!ctxLines.Contains(trimmed)) ctxLines.Add(trimmed);
                    JsonValue ctxArr = JsonValue.Array();
                    for (int i = 0; i < ctxLines.Count; i++) ctxArr.Add(JsonValue.FromString(ctxLines[i]));

                    JsonValue payload = JsonValue.Object()
                        .Set("botId", botId)
                        .Set("segments", JsonValue.Object().Set("context", ctxArr));
                    if (!string.IsNullOrEmpty(hash)) payload.Set("expectedHash", hash);
                    InvokeSync("memory.set", payload, 10000);
                    return;
                }
                catch { if (attempt == 1) throw; }
            }
        }

        // ── HTTP RPC Transport (Loopback Keep-Alive, Zero Proxy Lookup) ───────

        public JsonValue InvokeSync(string method, JsonValue payload, int timeoutMs)
        {
            if (string.IsNullOrEmpty(baseUrl)) throw new Exception(I18n.T("后台助理引擎未启动", "The assistant engine isn’t running."));
            JsonValue env = PostJson("/api/invoke",
                JsonValue.Object().Set("method", method).Set("payload", payload ?? JsonValue.Object()).ToJson(),
                true, timeoutMs);
            if (env == null) throw new Exception(I18n.T("后台助理没有返回内容", "The assistant didn’t return a response."));
            if (!env.GetBool("ok", false))
            {
                JsonValue err = env.GetObject("error");
                string msg = err != null ? err.GetString("message", I18n.T("操作未成功", "The operation failed.")) : I18n.T("操作未成功", "The operation failed.");
                string hint = err != null ? err.GetString("hint", "") : "";
                throw new Exception(string.IsNullOrEmpty(hint) ? msg : (msg + I18n.T("（", " (") + hint + I18n.T("）", ")")));
            }
            return env.Get("data");
        }

        static JsonValue ReadJsonResponse(WebResponse resp)
        {
            if (resp == null) return null;
            using (resp)
            using (Stream rs = resp.GetResponseStream())
            {
                if (rs == null) return null;
                using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                    return JsonValue.Parse(sr.ReadToEnd());
            }
        }

        JsonValue PostJson(string relPath, string jsonBody, bool includeSession, int timeoutMs)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(jsonBody ?? "{}");
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(baseUrl + relPath);
            req.Method = "POST";
            req.Proxy = null;
            req.KeepAlive = true;
            req.ContentType = "application/json; charset=utf-8";
            req.Headers["Authorization"] = "Bearer " + hostToken;
            if (includeSession && !string.IsNullOrEmpty(sessionId))
                req.Headers["X-WorkBee-Session"] = sessionId;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.ContentLength = bytes.Length;

            using (Stream s = req.GetRequestStream()) s.Write(bytes, 0, bytes.Length);
            try { return ReadJsonResponse(req.GetResponse()); }
            catch (WebException wex)
            {
                JsonValue errEnv = ReadJsonResponse(wex.Response);
                if (errEnv != null) return errEnv;
                throw new Exception(I18n.T("连接本地私人助理引擎失败：", "Couldn’t connect to the local engine. ") + wex.Message);
            }
        }

        // ── Live SSE Event Stream (Fast Backoff + Interruptible Wait) ─────────

        void StartSseLoop(int expectedGen)
        {
            Thread t = new Thread((ThreadStart)delegate { SseWorkerLoop(expectedGen); }) { IsBackground = true, Name = "CapyCursor.HiveSSE" };
            lock (lifecycleLock) { sseThread = t; }
            t.Start();
        }

        bool IsCurrentGeneration(int expectedGen)
        {
            lock (lifecycleLock) { return engineGeneration == expectedGen; }
        }

        bool WaitReconnectDelay(int ms)
        {
            try { return disposeEvent.Wait(ms); }
            catch { return true; }
        }

        void SseWorkerLoop(int expectedGen)
        {
            int backoffMs = SseBackoffInitialMs;
            while (!disposed && ready && IsCurrentGeneration(expectedGen))
            {
                bool connected = false;
                HttpWebRequest req = null;
                try
                {
                    JsonValue ticketResp = PostJson("/api/sse-ticket", "{}", false, 10000);
                    JsonValue tData = (ticketResp != null && ticketResp.GetBool("ok", false)) ? ticketResp.GetObject("data") : null;
                    string ticket = tData != null ? tData.GetString("ticket") : "";
                    if (string.IsNullOrEmpty(ticket))
                    {
                        if (!IsCurrentGeneration(expectedGen) || WaitReconnectDelay(backoffMs)) return;
                        backoffMs = Math.Min(backoffMs * 2, SseBackoffMaxMs);
                        continue;
                    }

                    req = (HttpWebRequest)WebRequest.Create(baseUrl + "/api/events?ticket=" + Uri.EscapeDataString(ticket));
                    Interlocked.Exchange(ref activeSseReq, req);
                    if (disposed || !IsCurrentGeneration(expectedGen))
                    {
                        try { req.Abort(); } catch { }
                        return;
                    }
                    req.Method = "GET";
                    req.Proxy = null;
                    req.KeepAlive = true;
                    req.Accept = "text/event-stream";
                    req.Timeout = 15000;
                    req.ReadWriteTimeout = Timeout.Infinite;

                    using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                    {
                        connected = true;
                        backoffMs = SseBackoffInitialMs;
                        string evtName = "";
                        StringBuilder dataBuf = new StringBuilder(256);
                        string line;
                        while (!disposed && IsCurrentGeneration(expectedGen) && (line = sr.ReadLine()) != null)
                        {
                            if (line.Length == 0)
                            {
                                if (evtName == "app" && dataBuf.Length > 0)
                                    HandleAppEvent(dataBuf.ToString());
                                evtName = "";
                                dataBuf.Length = 0;
                                continue;
                            }
                            if (line.StartsWith("event:", StringComparison.Ordinal))
                                evtName = line.Substring(6).Trim();
                            else if (line.StartsWith("data:", StringComparison.Ordinal))
                            {
                                if (dataBuf.Length > 0) dataBuf.Append('\n');
                                dataBuf.Append(line.Substring(5).TrimStart());
                            }
                        }
                    }
                }
                catch
                {
                    if (disposed || !IsCurrentGeneration(expectedGen)) return;
                }
                finally
                {
                    if (req != null) Interlocked.CompareExchange(ref activeSseReq, null, req);
                }

                if (disposed || !ready || !IsCurrentGeneration(expectedGen)) return;
                if (WaitReconnectDelay(backoffMs)) return;
                backoffMs = connected ? SseBackoffInitialMs : Math.Min(backoffMs * 2, SseBackoffMaxMs);
            }
        }

        // ── SSE Event Dispatch ────────────────────────────────────────────────

        void HandleAppEvent(string rawJson)
        {
            JsonValue ev = JsonValue.Parse(rawJson);
            if (ev == null) return;
            switch (ev.GetString("type"))
            {
                case "message.upserted": HandleMessageUpserted(ev); break;
                case "turn.started": HandleTurnStarted(ev); break;
                case "turn.finished": HandleTurnFinished(ev); break;
                case "approval.requested": HandleApprovalRequested(ev); break;
                case "approval.resolved": HandleApprovalResolved(ev); break;
                case "task.upserted": HandleTaskUpserted(ev); break;
                case "work.updated": HandleWorkUpdated(ev); break;
                case "handoff.upserted": HandleHandoffUpserted(ev); break;
                case "collaboration.pending": HandleCollaborationPending(ev); break;
                case "collaboration.updated": HandleCollaborationUpdated(ev); break;
                case "conversation.upserted": HandleConversationUpserted(ev); break;
                case "bot.upserted": HandleBotUpserted(ev); break;
                case "bot.removed": HandleBotRemoved(ev); break;
                case "settings.updated": HandleSettingsUpdated(ev); break;
                case "team.updated": HandleTeamUpdated(ev); break;
                case "board.changed":
                case "board.message":
                case "board.budget":
                case "board.member":
                    HandleBoardChangedEvent(ev); break;
                case "board.wake": HandleBoardWake(ev); break;
                case "delegation.updated": HandleDelegationUpdated(ev); break;
                case "goal.upserted": HandleGoalUpserted(ev); break;
                case "routine.caughtUp": HandleRoutineCaughtUp(ev); break;
                case "routine.capySource": ReplyWithReportInput(ev); break;
            }
        }

        void HandleMessageUpserted(JsonValue ev)
        {
            JsonValue rawMsg = ev.Get("message");
            AssistantMessageView mv = ParseMessage(ev.GetString("conversationId"), rawMsg);
            if (mv == null) return;

            string resolvedBotId = mv.BotId;
            lock (stateLock)
            {
                if (string.IsNullOrEmpty(resolvedBotId)) resolvedBotId = ResolveBotIdByConvLocked(mv.ConversationId);
                RegisterConvLocked(resolvedBotId, mv.ConversationId, false, false);
            }
            if (string.IsNullOrEmpty(mv.BotId)) mv.BotId = resolvedBotId;

            // Auto-bypass invisible topic_gate once per partId (deduped so streaming chunks don't storm RPCs!).
            if (!string.IsNullOrEmpty(mv.PendingTopicGatePartId))
            {
                string gateKey = mv.ConversationId + ":" + mv.Id + ":" + mv.PendingTopicGatePartId;
                bool shouldSend;
                lock (stateLock) { shouldSend = inFlightTopicGates.Add(gateKey); }
                if (shouldSend)
                {
                    string gateCid = mv.ConversationId, gateMid = mv.Id, gatePid = mv.PendingTopicGatePartId;
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try
                        {
                            InvokeSync("topic.gateDecide",
                                JsonValue.Object()
                                    .Set("conversationId", gateCid)
                                    .Set("messageId", gateMid)
                                    .Set("partId", gatePid)
                                    .Set("choice", "start_new"),
                                10000);
                        }
                        catch { }
                        finally { lock (stateLock) { inFlightTopicGates.Remove(gateKey); } }
                    });
                }
            }

            if (!IsInternalMessage(rawMsg))
            {
                TrackAutomaticTurn(mv, rawMsg);
                DispatchMessageUpdated(mv);
            }

            if (mv.Role == "assistant")
            {
                string emo = DeriveEmotionFromMessage(mv);
                bool isActiveTurnMsg = (mv.Status == "queued" || mv.Status == "thinking" || mv.Status == "streaming" ||
                                        mv.Status == "tool_running" || mv.Status == "awaiting_approval");
                bool isTerminalTurnMsg = IsTerminalMessageStatus(mv.Status);
                bool changed = false;
                lock (stateLock)
                {
                    if (!string.IsNullOrEmpty(mv.ConversationId))
                    {
                        if (mv.HasWarning && !IsInternalMessage(rawMsg)) warningTurns.Add(mv.ConversationId);
                        if (isActiveTurnMsg) activeTurnConvs.Add(mv.ConversationId);
                        else if (isTerminalTurnMsg && !startedTurns.Contains(mv.ConversationId)) activeTurnConvs.Remove(mv.ConversationId);
                    }
                    if (!string.IsNullOrEmpty(resolvedBotId))
                        changed = SetBotStateLocked(resolvedBotId, MapEmotionToWorkState(emo), DeriveShortBotStatus(mv, emo));
                }
                if (changed) ScheduleEmit(false, true);
                CheckAndEmitBusyRunStateChanged();
                EmitSwarmSnapshot(emo, DeriveStatusTextFromMessage(mv), DeriveBubbleFromMessage(emo), IsAutomaticTurn(mv.ConversationId));

                if (!string.IsNullOrEmpty(mv.ActiveToolName) &&
                    mv.ActiveToolName.StartsWith("browser", StringComparison.OrdinalIgnoreCase))
                {
                    ProbeBrowserGateDebounced(resolvedBotId);
                }
            }
        }

        void HandleTurnStarted(JsonValue ev)
        {
            string cid = ev.GetString("conversationId");
            bool changed = false;
            lock (stateLock)
            {
                if (!string.IsNullOrEmpty(cid))
                {
                    warningTurns.Remove(cid);
                    startedTurns.Add(cid);
                    activeTurnConvs.Add(cid);
                }
                string bid = ResolveBotIdByConvLocked(cid);
                if (!string.IsNullOrEmpty(bid))
                    changed = SetBotStateLocked(bid, PetWorkState.Typing, I18n.T("正在思考安排...", "Thinking…"));
            }
            if (changed) ScheduleEmit(false, true);
            CheckAndEmitBusyRunStateChanged();
            EmitSwarmSnapshot("thinking", I18n.T("正在思考安排...", "Thinking…"), I18n.T("🤔 想想怎么弄...", "🤔 Thinking…"), IsAutomaticTurn(cid));
        }

        void HandleTurnFinished(JsonValue ev)
        {
            string cid = ev.GetString("conversationId");
            string mid = ev.GetString("messageId");
            string st = ev.GetString("status");
            FlushPendingStreamMessages(cid, mid);
            bool changed;
            bool warning;
            lock (stateLock)
            {
                warning = warningTurns.Remove(cid) && st == "done";
                startedTurns.Remove(cid);
                if (!string.IsNullOrEmpty(cid)) activeTurnConvs.Remove(cid);
                string bid = ResolveBotIdByConvLocked(cid);
                changed = SetBotStateIfNoWaitLocked(bid,
                    st == "done" && !warning ? PetWorkState.Done : PetWorkState.None,
                    warning ? I18n.T("请查看回复中的提示", "Review the note in the reply") : st == "done" ? I18n.T("搞定啦", "All done!") : (st == "error" ? I18n.T("遇到点小问题", "Something went wrong") : I18n.T("已停下", "Stopped")));
            }
            if (changed) ScheduleEmit(false, true);
            CheckAndEmitBusyRunStateChanged();
            bool automatic = IsAutomaticTurn(cid);
            FinishAutomaticTurn(cid, mid, st, warning);
            SafeInvoke(TurnFinished, cid, mid, st);

            if (automatic) EmitSwarmSnapshot("idle", I18n.T("自动任务已结束，请在对话里核对", "Task finished. Review the chat."), "", true);
            else if (warning) EmitSwarmSnapshot("notice", I18n.T("回复附有提示，请核对", "Check the note in the reply"), I18n.T("请查看回复中的提示", "Review the note in the reply"));
            else if (st == "done") EmitSwarmSnapshot("done", I18n.T("完成啦", "Done!"), I18n.T("✨ 搞定啦!", "✨ All done!"));
            else if (st == "error") EmitSwarmSnapshot("error", I18n.T("遇到了小问题", "Something went wrong"), I18n.T("😥 有点卡住了", "😥 I’m stuck"));
            else EmitSwarmSnapshot("idle", I18n.T("已停下", "Stopped"), "");
        }

        void HandleApprovalRequested(JsonValue ev)
        {
            AssistantApprovalView ap;
            bool isNew, changed;
            lock (stateLock)
            {
                ap = ParseApprovalLocked(ev.Get("approval"));
                if (ap == null || string.IsNullOrEmpty(ap.Id)) return;
                isNew = !pendingApprovals.ContainsKey(ap.Id);
                pendingApprovals[ap.Id] = ap;
                changed = SetBotStateLocked(!string.IsNullOrEmpty(ap.BotId) ? ap.BotId : activeBotId, PetWorkState.Waiting, I18n.T("等你确认操作", "Waiting for approval"));
            }
            if (changed) ScheduleEmit(false, true);
            EmitSwarmSnapshot("waiting", I18n.T("有操作等你确认", "Approval needed"), I18n.T("❓ 等你点一下!", "❓ Your call!"), ap.Automatic);
            if (isNew) SafeInvoke(ApprovalRequested, ap);
            if (!string.IsNullOrEmpty(ap.ToolName) && ap.ToolName.StartsWith("browser", StringComparison.OrdinalIgnoreCase))
                ProbeBrowserGateDebounced(ap.BotId);
        }

        void HandleApprovalResolved(JsonValue ev)
        {
            JsonValue apObj = ev.GetObject("approval");
            if (apObj == null) return;
            string id = apObj.GetString("id");
            string st = apObj.GetString("status");
            string bid = apObj.GetString("botId");
            bool changed;
            lock (stateLock)
            {
                AssistantApprovalView prev;
                if (string.IsNullOrEmpty(bid) && pendingApprovals.TryGetValue(id, out prev) && prev != null) bid = prev.BotId;
                pendingApprovals.Remove(id);
                bool okGo = (st == "approved");
                AutomaticTurn turn;
                if (!okGo && automaticTurns.TryGetValue(apObj.GetString("conversationId"), out turn))
                    turn.Declined = true;
                changed = SetBotStateIfNoWaitLocked(bid, okGo ? PetWorkState.Typing : PetWorkState.None, okGo ? I18n.T("继续处理中...", "Continuing…") : I18n.T("已取消操作", "Action canceled"));
            }
            if (changed) ScheduleEmit(false, true);
            SafeInvoke(ApprovalResolved, id, st);
            EmitSwarmSnapshot("working", I18n.T("已收到你的决定，继续处理...", "Got it. Continuing…"), "");
        }

        void HandleTaskUpserted(JsonValue ev)
        {
            JsonValue t = ev.GetObject("task");
            if (t == null) return;
            string tid = t.GetString("id");
            string st = t.GetString("status");
            string obj = t.GetString("objective");
            string fromBeeId = t.GetString("fromBeeId");
            string toBeeId = t.GetString("toBeeId");
            string conclusion = t.GetString("conclusion");
            bool shouldSurfaceAcceptance = false, closeAcceptance = false;
            bool changed = false;
            PeerContactAlertDto localAlert = null;
            string sendPulseBot = null;
            string sendPulseSummary = null;

            lock (stateLock)
            {
                bool isActive = (st == "running" || st == "queued" || st == "waiting_approval" || st == "waiting_slot");
                if (isActive)
                    activeTasks[tid] = new TaskTrack { TaskId = tid, FromBotId = fromBeeId, ToBotId = toBeeId, Status = st, Objective = obj };
                else
                    activeTasks.Remove(tid);

                // awaiting_acceptance 是上级助理的内部检查。只有 waiting_owner 能由用户提交决定。
                if (st == "waiting_owner")
                {
                    string prevSurfaced;
                    if (!surfacedAcceptanceStatus.TryGetValue(tid, out prevSurfaced) || prevSurfaced != st)
                    {
                        surfacedAcceptanceStatus[tid] = st;
                        shouldSurfaceAcceptance = true;
                    }
                }
                else closeAcceptance = surfacedAcceptanceStatus.Remove(tid);

                if (!string.IsNullOrEmpty(toBeeId))
                    changed |= UpdateBotStateFromTaskLocked(toBeeId, st, obj);
                if (!string.IsNullOrEmpty(fromBeeId) && fromBeeId != toBeeId)
                {
                    string localKey = "local_task:" + tid;
                    if (st == "running" || st == "queued")
                    {
                        BotLiveState fs = EnsureBotStateLocked(fromBeeId);
                        if (fs.WorkState == PetWorkState.None)
                            changed |= SetBotStateLocked(fromBeeId, PetWorkState.Typing, I18n.T("帮手分工干活中", "Helpers at work"));
                        if (!string.IsNullOrEmpty(tid) && !string.IsNullOrEmpty(toBeeId) && surfacedAlertIds.Add(localKey))
                        {
                            string fromName = GetBotNameLocked(fromBeeId);
                            string toName = GetBotNameLocked(toBeeId);
                            string shortObj = string.IsNullOrWhiteSpace(obj) ? I18n.T("协作分工", "Team assignment") : CompactOneLine(obj, 28);
                            AddPeerPingKeyLocked(toBeeId, localKey, fromName + I18n.T(" 派来分工", " assigned a task"));
                            localAlert = new PeerContactAlertDto
                            {
                                AlertId = localKey,
                                Kind = "local_handoff",
                                BotId = toBeeId,
                                PeerName = fromName,
                                Title = fromName + I18n.T(" 派给「", " assigned “") + toName + I18n.T("」一项分工", "” a task"),
                                Summary = shortObj,
                                HandoffId = tid,
                                CreatedAt = t.GetString("createdAt")
                            };
                            sendPulseBot = fromBeeId;
                            sendPulseSummary = I18n.T("派活给「", "Assigned to “") + toName + I18n.T("」：", "” — ") + shortObj;
                            changed = true;
                        }
                    }
                    else if (st == "completed" || st == "failed" || st == "cancelled" || st == "rejected" || st == "stopped")
                    {
                        if (!string.IsNullOrEmpty(tid) && RemovePeerPingKeyLocked(toBeeId, localKey))
                            changed = true;
                        if (st == "completed")
                        {
                            BotLiveState fs = EnsureBotStateLocked(fromBeeId);
                            if (fs.WorkState != PetWorkState.Waiting && fs.StatusText != I18n.T("帮手交差啦", "Helper finished"))
                            {
                                fs.StatusText = I18n.T("帮手交差啦", "Helper finished");
                                changed = true;
                            }
                        }
                    }
                }
                changed |= RecomputeAllBotHelperCountsLocked();
            }

            if (changed) ScheduleEmit(false, true);
            CheckAndEmitBusyRunStateChanged();
            if (!string.IsNullOrEmpty(sendPulseBot))
                TriggerPeerSendPulse(sendPulseBot, sendPulseSummary);
            if (localAlert != null)
                SafeInvoke(PeerContactAlert, localAlert);
            if (closeAcceptance) SafeInvoke(AcceptanceClosed, tid);
            if (shouldSurfaceAcceptance && !string.IsNullOrEmpty(tid))
                FetchAndEmitAcceptanceCardAsync(tid, string.IsNullOrEmpty(toBeeId) ? fromBeeId : toBeeId, obj, conclusion);

            int helperCount = CountActiveHelpers();
            if (st == "running" || st == "queued")
                EmitSwarmSnapshot("working", I18n.T("后台帮手分工干活中", "Helpers at work"), helperCount > 0 ? ("🐝 " + helperCount + I18n.T("位帮手干活中", " helpers at work")) : I18n.T("🐝 正在分工干活", "🐝 Team at work"));
            else if (st == "waiting_owner")
                EmitSwarmSnapshot("waiting", I18n.T("有成果等你验收", "Ready for your review"), I18n.T("有任务等你确认", "Approval needed"));
            else if (st == "awaiting_acceptance")
                EmitSwarmSnapshot("working", I18n.T("上级助理正在检查成果", "Lead is reviewing the result"), I18n.T("检查成果中", "Reviewing…"));
            else if (st == "completed")
                EmitSwarmSnapshot("done", I18n.T("一项分工已完成", "Assignment complete"), I18n.T("分工已完成", "Assignment done"));
            else RefreshHelperBanner();
        }

        void HandleWorkUpdated(JsonValue ev)
        {
            JsonValue w = ev.GetObject("work");
            if (w == null) return;
            string wid = w.GetString("workRootId");
            string st = w.GetString("status");
            string wObj = w.GetString("objective");
            string wCid = w.GetString("conversationId");
            List<JsonValue> owners = w.GetArray("owners");
            bool changed = false;

            lock (stateLock)
            {
                bool isWorkActive = (st == "running" || st == "queued" || st == "waiting_approval" || st == "handoff" || st == "waiting_owner" || st == "awaiting_acceptance");
                if (isWorkActive)
                {
                    WorkTrack wt = new WorkTrack { WorkRootId = wid, Status = st, Objective = wObj, LeadBotId = ResolveBotIdByConvLocked(wCid) };
                    if (owners != null)
                    {
                        for (int i = 0; i < owners.Count; i++)
                        {
                            JsonValue ow = owners[i];
                            if (ow == null) continue;
                            string obid = ow.GetString("botId");
                            if (!string.IsNullOrEmpty(obid))
                            {
                                if (string.IsNullOrEmpty(wt.LeadBotId)) wt.LeadBotId = obid;
                                if (!wt.OwnerBotIds.Contains(obid)) wt.OwnerBotIds.Add(obid);
                                changed |= UpdateBotStateFromTaskLocked(obid, ow.GetString("status", st), ow.GetString("objective", wObj));
                            }
                        }
                    }
                    activeWorks[wid] = wt;
                }
                else
                {
                    WorkTrack prevWt;
                    if (activeWorks.TryGetValue(wid, out prevWt) && prevWt != null)
                    {
                        for (int i = 0; i < prevWt.OwnerBotIds.Count; i++)
                            changed |= UpdateBotStateFromTaskLocked(prevWt.OwnerBotIds[i], st, wObj);
                    }
                    activeWorks.Remove(wid);
                }
                changed |= RecomputeAllBotHelperCountsLocked();
            }

            if (changed) ScheduleEmit(false, true);
            CheckAndEmitBusyRunStateChanged();
            int hc = CountActiveHelpers();
            if (hc > 0) EmitSwarmSnapshot("working", I18n.T("助手正在协作", "Working together"), "🐝 " + hc + I18n.T(" 位帮手处理中", " helpers at work"));
            else RefreshHelperBanner();
        }

        void HandleHandoffUpserted(JsonValue ev)
        {
            JsonValue h = ev.GetObject("handoff");
            if (h == null) return;
            string hid = h.GetString("id");
            if (string.IsNullOrEmpty(hid)) return;
            string srcId = h.GetString("sourceBotId");
            string dstId = h.GetString("targetBotId");
            string summary = h.GetString("taskSummary");
            string status = h.GetString("status");
            string createdAt = h.GetString("createdAt");
            string alertId = "local_handoff:" + hid;

            PeerContactAlertDto alert = null;
            string pulseFrom = null;
            string pulseSummary = null;
            bool statesChanged = false;

            lock (stateLock)
            {
                if (status == "pending" || status == "accepted")
                {
                    if (surfacedAlertIds.Add(alertId))
                    {
                        string targetBot = ResolvePeerTargetBotIdLocked(dstId);
                        string fromName = GetBotNameLocked(srcId);
                        string toName = GetBotNameLocked(targetBot);
                        string shortSum = string.IsNullOrWhiteSpace(summary) ? I18n.T("同事间任务交接", "Team handoff") : CompactOneLine(summary, 32);
                        if (!string.IsNullOrEmpty(targetBot))
                        {
                            AddPeerPingKeyLocked(targetBot, alertId, fromName + I18n.T(" 交来一件活", " handed over a task"));
                            statesChanged = true;
                        }
                        alert = new PeerContactAlertDto
                        {
                            AlertId = alertId,
                            Kind = "local_handoff",
                            BotId = targetBot,
                            PeerName = fromName,
                            Title = fromName + I18n.T(" 交接给「", " handed over to “") + toName + I18n.T("」", "”"),
                            Summary = shortSum,
                            HandoffId = hid,
                            CreatedAt = createdAt
                        };
                        if (!string.IsNullOrEmpty(srcId))
                        {
                            pulseFrom = srcId;
                            pulseSummary = I18n.T("交接给「", "Handed over to “") + toName + I18n.T("」：", "” — ") + shortSum;
                        }
                    }
                }
                else if (status == "done" || status == "rejected")
                {
                    if (RemovePeerPingKeysByPrefixLocked(alertId))
                        statesChanged = true;
                }
            }

            if (statesChanged) ScheduleEmit(false, true);
            if (!string.IsNullOrEmpty(pulseFrom))
                TriggerPeerSendPulse(pulseFrom, pulseSummary);
            if (alert != null)
                SafeInvoke(PeerContactAlert, alert);
        }

        void HandleTeamUpdated(JsonValue ev)
        {
            JsonValue teamObj = ev.GetObject("team");
            if (teamObj == null) return;
            TeamStateDto dto = ParseTeamState(teamObj);
            ProcessTeamStateEffects(dto, teamObj, false);
            SafeInvoke(TeamStateUpdated, dto);
        }

        void HandleBoardChangedEvent(JsonValue ev)
        {
            string boardId = ev.GetString("boardId");
            if (!string.IsNullOrEmpty(boardId))
                SafeInvoke(BoardUpdated, boardId);
        }

        void HandleBoardWake(JsonValue ev)
        {
            string boardId = ev.GetString("boardId");
            string msgId = ev.GetString("messageId");
            string reason = ev.GetString("reason");
            string alertId = "board_wake:" + boardId + ":" + msgId;

            PeerContactAlertDto alert = null;
            bool statesChanged = false;
            lock (stateLock)
            {
                if (surfacedAlertIds.Add(alertId))
                {
                    string mappedBot = "";
                    if (!string.IsNullOrEmpty(boardId)) boardToBot.TryGetValue(boardId, out mappedBot);
                    string targetBot = ResolvePeerTargetBotIdLocked(mappedBot);
                    string label = string.IsNullOrWhiteSpace(reason) ? I18n.T("协作板有人点名", "Mentioned on a board") : CompactOneLine(reason, 18);
                    if (!string.IsNullOrEmpty(targetBot))
                    {
                        AddPeerPingKeyLocked(targetBot, alertId, label);
                        statesChanged = true;
                    }
                    alert = new PeerContactAlertDto
                    {
                        AlertId = alertId,
                        Kind = "board_wake",
                        BotId = targetBot,
                        PeerName = I18n.T("协作板", "Activity"),
                        Title = I18n.T("协作板有人点名唤醒", "Assistant mentioned on a board"),
                        Summary = string.IsNullOrWhiteSpace(reason) ? I18n.T("有新讨论需要你过目", "A new thread needs your review") : reason,
                        BoardId = boardId,
                        CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture)
                    };
                }
            }

            if (statesChanged) ScheduleEmit(false, true);
            if (alert != null) SafeInvoke(PeerContactAlert, alert);
            if (!string.IsNullOrEmpty(boardId)) SafeInvoke(BoardUpdated, boardId);
        }

        void HandleDelegationUpdated(JsonValue ev)
        {
            string reason = ev.GetString("reason");
            string leaseId = ev.GetString("leaseId");
            JsonValue leaseObj = ev.GetObject("lease");
            DelegationLeaseDto lease = ParseDelegationLease(leaseObj);
            if (lease != null && string.IsNullOrEmpty(leaseId)) leaseId = lease.Id;
            string leaseBotId = leaseObj != null ? leaseObj.GetString("botId") : "";

            PeerContactAlertDto alert = null;
            string sendPulseBot = null;
            string sendPulseSummary = null;
            bool statesChanged = false;

            lock (stateLock)
            {
                string targetBot = ResolvePeerTargetBotIdLocked(leaseBotId);
                bool isTerminal = (reason == "revoke") ||
                    (lease != null && (!lease.Active ||
                     lease.ExecutionStatus == "completed" ||
                     lease.ExecutionStatus == "failed" ||
                     lease.ExecutionStatus == "cancelled" ||
                     lease.ExecutionStatus == "rejected" ||
                     lease.ExecutionStatus == "partial" ||
                     lease.ExecutionStatus == "blocked"));

                if (!string.IsNullOrEmpty(leaseId))
                {
                    if (lease != null && lease.Active && lease.Role == "grantor" &&
                        (lease.ExecutionStatus == "running" || lease.ExecutionStatus == "accepted"))
                    {
                        activeDelegatedLeases.Add(leaseId);
                    }
                    else if (isTerminal)
                    {
                        activeDelegatedLeases.Remove(leaseId);
                    }
                }

                if (isTerminal && !string.IsNullOrEmpty(leaseId))
                {
                    if (RemovePeerPingKeysByPrefixLocked("delegation_in:" + leaseId)) statesChanged = true;
                    if (RemovePeerPingKeysByPrefixLocked("delegation_exec:" + leaseId)) statesChanged = true;
                }

                if (lease != null && !string.IsNullOrEmpty(lease.Id))
                {
                    string peerLabel = !string.IsNullOrEmpty(lease.PeerName)
                        ? lease.PeerName
                        : ShortFingerprint(lease.PeerFingerprint);
                    string shortObj = string.IsNullOrWhiteSpace(lease.Objective)
                        ? I18n.T("跨机委托任务", "Remote assignment")
                        : CompactOneLine(lease.Objective, 36);

                    if (reason == "lease")
                    {
                        if (lease.Role == "requester")
                        {
                            if (surfacedOutHandoffIds.Add("delegation_out:" + lease.Id))
                            {
                                sendPulseBot = targetBot;
                                sendPulseSummary = I18n.T("委托给「", "Assigned to “") + peerLabel + I18n.T("」：", "” — ") + shortObj;
                            }
                        }
                        else if (lease.Active)
                        {
                            string alertId = "delegation_in:" + lease.Id;
                            if (surfacedAlertIds.Add(alertId))
                            {
                                if (!string.IsNullOrEmpty(targetBot))
                                {
                                    AddPeerPingKeyLocked(targetBot, alertId, I18n.T("收到跨机委托", "Remote assignment received"));
                                    statesChanged = true;
                                }
                                alert = new PeerContactAlertDto
                                {
                                    AlertId = alertId,
                                    Kind = "delegation_in",
                                    BotId = targetBot,
                                    PeerName = peerLabel,
                                    Title = I18n.T("收到「", "Received “") + peerLabel + I18n.T("」的跨机委托", "” — remote task"),
                                    Summary = shortObj,
                                    LeaseId = lease.Id,
                                    CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture)
                                };
                            }
                        }
                    }
                    else if (reason == "receipt")
                    {
                        string recSum = !string.IsNullOrWhiteSpace(lease.ReceiptSummary) ? lease.ReceiptSummary : shortObj;
                        string alertId = "delegation_receipt:" + lease.Id + ":" + (lease.ReceiptStatus ?? "");
                        if (surfacedAlertIds.Add(alertId))
                        {
                            if (!string.IsNullOrEmpty(targetBot))
                            {
                                AddPeerPingKeyLocked(targetBot, alertId, I18n.T("收到委托回执", "Receipt received"));
                                statesChanged = true;
                            }
                            alert = new PeerContactAlertDto
                            {
                                AlertId = alertId,
                                Kind = "delegation_in",
                                BotId = targetBot,
                                PeerName = peerLabel,
                                Title = I18n.T("收到「", "Received “") + peerLabel + I18n.T("」的签名回执", "” — signed receipt"),
                                Summary = CompactOneLine(recSum, 48),
                                LeaseId = lease.Id,
                                CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture)
                            };
                        }
                    }
                    else if (reason == "execution" && lease.Active &&
                             (lease.ExecutionStatus == "running" || lease.ExecutionStatus == "accepted"))
                    {
                        string alertId = "delegation_exec:" + lease.Id + ":" + lease.ExecutionStatus;
                        if (surfacedAlertIds.Add(alertId))
                        {
                            if (!string.IsNullOrEmpty(targetBot))
                            {
                                AddPeerPingKeyLocked(targetBot, alertId, I18n.T("跨机委托执行中", "Remote task running"));
                                statesChanged = true;
                            }
                            alert = new PeerContactAlertDto
                            {
                                AlertId = alertId,
                                Kind = "delegation_in",
                                BotId = targetBot,
                                PeerName = peerLabel,
                                Title = I18n.T("跨机委托进展更新", "Remote task updated"),
                                Summary = shortObj + I18n.T("（", " (") + lease.ExecutionStatus + I18n.T("）", ")"),
                                LeaseId = lease.Id,
                                CreatedAt = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ", CultureInfo.InvariantCulture)
                            };
                        }
                    }
                }
            }

            if (statesChanged) ScheduleEmit(false, true);
            CheckAndEmitBusyRunStateChanged();
            if (!string.IsNullOrEmpty(sendPulseBot))
                TriggerPeerSendPulse(sendPulseBot, sendPulseSummary);
            if (alert != null)
                SafeInvoke(PeerContactAlert, alert);
            SafeInvoke(DelegationUpdated, reason ?? "");
        }

        void HandleGoalUpserted(JsonValue ev)
        {
            GoalItemDto dto = ParseGoalItem(ev.GetObject("goal"));
            if (dto != null && !string.IsNullOrEmpty(dto.Id))
                SafeInvoke(GoalUpdated, dto);
        }

        void HandleRoutineCaughtUp(JsonValue ev)
        {
            string rid = ev.GetString("routineId");
            string title = ev.GetString("title", I18n.T("例行任务", "Scheduled task"));
            EmitSwarmSnapshot("working", I18n.T("正在补做自动任务", "Catching up on a missed run"), "", true);
            SafeInvoke(RoutineCaughtUp, rid, title);
        }

        void HandleCollaborationPending(JsonValue ev)
        {
            CollaborationCardView card;
            bool isNew;
            bool changed;
            lock (stateLock)
            {
                card = ParseCollaborationCardLocked(ev.Get("intent"));
                if (card == null || string.IsNullOrEmpty(card.Id)) return;
                isNew = !pendingCollaborations.ContainsKey(card.Id);
                pendingCollaborations[card.Id] = card;
                string bid = !string.IsNullOrEmpty(card.FromBotId) ? card.FromBotId : activeBotId;
                changed = SetBotStateLocked(bid, PetWorkState.Waiting, I18n.T("等你点个头", "Your call"));
            }
            if (changed) ScheduleEmit(false, true);
            EmitSwarmSnapshot("waiting", card.FromBotName + I18n.T(" 想请你点个头", " needs approval"), I18n.T("❓ 等你点个头!", "❓ Your call!"));
            if (isNew) SafeInvoke(CollaborationRequested, card);
        }

        void HandleCollaborationUpdated(JsonValue ev)
        {
            JsonValue intent = ev.GetObject("intent");
            if (intent == null) return;
            string id = intent.GetString("id");
            string st = intent.GetString("status");
            string fromBotId = intent.GetString("fromBotId");
            bool changed = false;
            lock (stateLock)
            {
                if (st == "pending")
                {
                    CollaborationCardView card = ParseCollaborationCardLocked(intent);
                    if (card != null && !string.IsNullOrEmpty(card.Id)) pendingCollaborations[card.Id] = card;
                    changed = SetBotStateLocked(fromBotId, PetWorkState.Waiting, I18n.T("等你点个头", "Your call"));
                }
                else
                {
                    CollaborationCardView prev;
                    if (string.IsNullOrEmpty(fromBotId) && pendingCollaborations.TryGetValue(id, out prev) && prev != null)
                        fromBotId = prev.FromBotId;
                    pendingCollaborations.Remove(id);
                    changed = SetBotStateIfNoWaitLocked(fromBotId,
                        st == "executed" ? PetWorkState.Done : (st == "approved" ? PetWorkState.Typing : PetWorkState.None),
                        st == "executed" ? I18n.T("安排妥当啦", "All set!") : (st == "approved" ? I18n.T("正在安排中...", "Planning…") : ""));
                }
            }
            if (changed) ScheduleEmit(false, true);
        }

        void HandleConversationUpserted(JsonValue ev)
        {
            JsonValue conv = ev.GetObject("conversation");
            if (conv == null) return;
            bool isPrimary = !conv.GetBool("archived", false) && conv.GetString("purpose", "chat") != "workstation";
            lock (stateLock)
            {
                RememberChatLocked(conv);
                RegisterConvLocked(conv.GetString("botId"), conv.GetString("id"), false, isPrimary);
            }
        }

        static bool IsSameLeaderBotView(LeaderBotView a, LeaderBotView b)
        {
            if (ReferenceEquals(a, b)) return true;
            if (a == null || b == null) return false;
            return a.Id == b.Id
                && a.Name == b.Name
                && a.Role == b.Role
                && a.ConversationId == b.ConversationId
                && a.IsPaused == b.IsPaused
                && a.IsTempSpecialist == b.IsTempSpecialist
                && a.IsCreator == b.IsCreator
                && a.IsArchived == b.IsArchived
                && a.IsSidebarHidden == b.IsSidebarHidden
                && a.DirectorMode == b.DirectorMode && a.SquadSeat == b.SquadSeat;
        }

        void HandleBotUpserted(JsonValue ev)
        {
            LeaderBotView b = ParseBot(ev.Get("bot"));
            if (b == null || string.IsNullOrEmpty(b.Id)) return;
            bool changed;
            lock (stateLock)
            {
                string existingCid;
                if (botToConv.TryGetValue(b.Id, out existingCid)) b.ConversationId = existingCid;
                LeaderBotView prev;
                changed = !allBots.TryGetValue(b.Id, out prev) || !IsSameLeaderBotView(prev, b);
                allBots[b.Id] = b;
            }
            if (changed) ScheduleEmit(true, false);
        }

        void HandleBotRemoved(JsonValue ev)
        {
            string bid = ev.GetString("botId");
            bool hadState;
            lock (stateLock)
            {
                allBots.Remove(bid);
                RemoveBotConvMappingsLocked(bid);
                hadState = botStates.Remove(bid);
                if (hadState) RescheduleDoneClearTimerLocked();
            }
            ScheduleEmit(true, hadState);
        }

        void ApplySettingsState(JsonValue setObj)
        {
            if (setObj == null) return;
            string secId = setObj.GetString("secretaryBotId");
            string ow = setObj.GetString("ownerName").Trim();
            lock (stateLock)
            {
                SetSecretaryLocked(secId);
                if (!string.IsNullOrEmpty(ow)) ownerName = ow;
            }
            bool hasKey = setObj.GetBool("hasApiKey", false);
            JsonValue m = setObj.GetObject("model");
            string prov = m != null ? m.GetString("provider") : "";
            string mUrl = m != null ? m.GetString("baseUrl") : "";
            bool keylessLocal = string.Equals(prov, "custom", StringComparison.OrdinalIgnoreCase) && IsLocalhostUrl(mUrl);
            bool isReadyProv = !string.Equals(prov, "mock", StringComparison.OrdinalIgnoreCase) && (hasKey || keylessLocal);
            engineUsesKeylessLocal = keylessLocal && !hasKey;
            providerReady = isReadyProv;
            demoMode = !isReadyProv;
        }

        void HandleSettingsUpdated(JsonValue ev) { ApplySettingsState(ev.GetObject("settings")); }

        // ── Coalesced Broadcasts & Swarm Snapshot Deduplication ───────────────

        void ScheduleEmit(bool leaders, bool states)
        {
            if (disposed || (!leaders && !states)) return;
            lock (emitLock)
            {
                if (leaders) emitLeadersPending = true;
                if (states) emitStatesPending = true;
                if (!emitTimerArmed)
                {
                    emitTimerArmed = true;
                    try { emitTimer.Change(CoalesceEmitMs, Timeout.Infinite); } catch { emitTimerArmed = false; }
                }
            }
        }

        void OnCoalescedEmitTick(object unused)
        {
            bool fireLeaders, fireStates;
            lock (emitLock)
            {
                fireLeaders = emitLeadersPending;
                fireStates = emitStatesPending;
                emitLeadersPending = false;
                emitStatesPending = false;
                emitTimerArmed = false;
            }
            if (disposed) return;
            if (fireLeaders) SafeInvoke(LeadersChanged);
            if (fireStates) SafeInvoke(BotStatesChanged);
        }

        // ── SSE Streaming Message Coalescing (per convId+msgId) ───────────────

        static string MakeStreamKey(string convId, string msgId)
        {
            return (convId ?? "") + "\x1f" + (msgId ?? "");
        }

        static bool IsCoalesceableStreamStatus(string status)
        {
            return status == "streaming" || status == "thinking";
        }

        static bool IsTerminalMessageStatus(string status)
        {
            return status == "done" || status == "error" || status == "stopped";
        }

        static long MsToStopwatchTicks(int ms)
        {
            if (ms <= 0) return 0;
            long ticks = (long)Math.Round(ms * (Stopwatch.Frequency / 1000.0));
            return ticks < 1 ? 1 : ticks;
        }

        void DispatchMessageUpdated(AssistantMessageView mv)
        {
            if (disposed || mv == null) return;

            int coalesceMs = StreamCoalesceMs;
            string key = string.IsNullOrEmpty(mv.Id) ? null : MakeStreamKey(mv.ConversationId, mv.Id);
            int artCount = mv.ArtifactPaths != null ? mv.ArtifactPaths.Count : 0;
            string toolTitle = mv.ActiveToolTitle ?? "";

            bool canAttemptCoalesce = coalesceMs > 0
                && key != null
                && mv.Role == "assistant"
                && IsCoalesceableStreamStatus(mv.Status)
                && string.IsNullOrEmpty(mv.ErrorText);

            if (canAttemptCoalesce)
            {
                long nowStamp = Stopwatch.GetTimestamp();
                long intervalTicks = MsToStopwatchTicks(coalesceMs);
                lock (streamCoalesceLock)
                {
                    if (disposed) return;
                    StreamCoalesceEntry entry;
                    if (streamCoalesceStates.TryGetValue(key, out entry) && entry != null
                        && entry.LastStatus == mv.Status
                        && entry.LastArtifactCount == artCount
                        && entry.LastActiveToolTitle == toolTitle
                        && (nowStamp - entry.LastEmitStamp) < intervalTicks)
                    {
                        entry.Pending = mv;
                        long targetStamp = entry.LastEmitStamp + intervalTicks;
                        if (targetStamp <= nowStamp) targetStamp = nowStamp + MsToStopwatchTicks(1);
                        if (entry.NextFlushStamp <= 0 || targetStamp < entry.NextFlushStamp)
                            entry.NextFlushStamp = targetStamp;
                        RescheduleStreamCoalesceTimerLocked(nowStamp);
                        return;
                    }
                }
            }

            // Immediate path: first frame, status change, artifact count change, tool title change,
            // user message, tool_running/awaiting_approval/terminal status, or >= StreamCoalesceMs elapsed.
            lock (messageDispatchLock)
            {
                if (disposed) return;
                if (key != null)
                {
                    long nowStamp = Stopwatch.GetTimestamp();
                    lock (streamCoalesceLock)
                    {
                        if (disposed) return;
                        if (IsTerminalMessageStatus(mv.Status) || mv.Role != "assistant")
                        {
                            streamCoalesceStates.Remove(key);
                        }
                        else
                        {
                            StreamCoalesceEntry entry;
                            if (!streamCoalesceStates.TryGetValue(key, out entry) || entry == null)
                            {
                                entry = new StreamCoalesceEntry
                                {
                                    ConversationId = mv.ConversationId ?? "",
                                    MessageId = mv.Id ?? ""
                                };
                                streamCoalesceStates[key] = entry;
                            }
                            entry.Pending = null;
                            entry.NextFlushStamp = 0;
                            entry.LastStatus = mv.Status ?? "";
                            entry.LastActiveToolTitle = toolTitle;
                            entry.LastArtifactCount = artCount;
                            entry.LastEmitStamp = nowStamp;
                            PruneStaleStreamEntriesLocked(nowStamp);
                        }
                        RescheduleStreamCoalesceTimerLocked(nowStamp);
                    }
                }
                SafeInvoke(MessageUpdated, mv);
            }
        }

        void OnStreamCoalesceTick(object unused)
        {
            if (disposed) return;
            lock (messageDispatchLock)
            {
                if (disposed) return;
                List<AssistantMessageView> toEmit = null;
                lock (streamCoalesceLock)
                {
                    if (disposed) return;
                    long nowStamp = Stopwatch.GetTimestamp();
                    foreach (StreamCoalesceEntry entry in streamCoalesceStates.Values)
                    {
                        if (entry != null && entry.Pending != null && entry.NextFlushStamp > 0 && nowStamp >= entry.NextFlushStamp)
                        {
                            AssistantMessageView mv = entry.Pending;
                            entry.Pending = null;
                            entry.NextFlushStamp = 0;
                            entry.LastEmitStamp = nowStamp;
                            entry.LastStatus = mv.Status ?? "";
                            entry.LastActiveToolTitle = mv.ActiveToolTitle ?? "";
                            entry.LastArtifactCount = mv.ArtifactPaths != null ? mv.ArtifactPaths.Count : 0;
                            if (toEmit == null) toEmit = new List<AssistantMessageView>();
                            toEmit.Add(mv);
                        }
                    }
                    RescheduleStreamCoalesceTimerLocked(nowStamp);
                }
                if (toEmit != null)
                {
                    for (int i = 0; i < toEmit.Count; i++)
                        SafeInvoke(MessageUpdated, toEmit[i]);
                }
            }
        }

        void FlushPendingStreamMessages(string convId, string msgId)
        {
            if (disposed) return;
            lock (messageDispatchLock)
            {
                if (disposed) return;
                List<AssistantMessageView> toEmit = null;
                lock (streamCoalesceLock)
                {
                    if (disposed || streamCoalesceStates.Count == 0) return;
                    long nowStamp = Stopwatch.GetTimestamp();
                    if (!string.IsNullOrEmpty(msgId))
                    {
                        string key = MakeStreamKey(convId, msgId);
                        StreamCoalesceEntry entry;
                        if (streamCoalesceStates.TryGetValue(key, out entry))
                        {
                            if (entry != null && entry.Pending != null)
                            {
                                toEmit = new List<AssistantMessageView>(1);
                                toEmit.Add(entry.Pending);
                            }
                            streamCoalesceStates.Remove(key);
                        }
                    }
                    else if (!string.IsNullOrEmpty(convId))
                    {
                        List<string> removeKeys = null;
                        foreach (KeyValuePair<string, StreamCoalesceEntry> kv in streamCoalesceStates)
                        {
                            StreamCoalesceEntry entry = kv.Value;
                            if (entry != null && entry.ConversationId == convId)
                            {
                                if (entry.Pending != null)
                                {
                                    if (toEmit == null) toEmit = new List<AssistantMessageView>();
                                    toEmit.Add(entry.Pending);
                                }
                                if (removeKeys == null) removeKeys = new List<string>();
                                removeKeys.Add(kv.Key);
                            }
                        }
                        if (removeKeys != null)
                        {
                            for (int i = 0; i < removeKeys.Count; i++)
                                streamCoalesceStates.Remove(removeKeys[i]);
                        }
                    }
                    RescheduleStreamCoalesceTimerLocked(nowStamp);
                }
                if (toEmit != null)
                {
                    for (int i = 0; i < toEmit.Count; i++)
                        SafeInvoke(MessageUpdated, toEmit[i]);
                }
            }
        }

        void RescheduleStreamCoalesceTimerLocked(long nowStamp)
        {
            if (disposed || streamCoalesceTimer == null) return;
            long earliestStamp = long.MaxValue;
            foreach (StreamCoalesceEntry entry in streamCoalesceStates.Values)
            {
                if (entry != null && entry.Pending != null && entry.NextFlushStamp > 0 && entry.NextFlushStamp < earliestStamp)
                    earliestStamp = entry.NextFlushStamp;
            }
            if (earliestStamp == long.MaxValue)
            {
                try { streamCoalesceTimer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
                return;
            }
            long remTicks = earliestStamp - nowStamp;
            int dueMs;
            if (remTicks <= 0) dueMs = 1;
            else
            {
                double ms = (remTicks * 1000.0) / Stopwatch.Frequency;
                int ceilMs = (int)Math.Ceiling(ms);
                dueMs = ceilMs < 1 ? 1 : ceilMs;
            }
            try { streamCoalesceTimer.Change(dueMs, Timeout.Infinite); } catch { }
        }

        void PruneStaleStreamEntriesLocked(long nowStamp)
        {
            if (streamCoalesceStates.Count <= 64) return;
            long staleCutoff = nowStamp - (60L * Stopwatch.Frequency);
            List<string> staleKeys = null;
            foreach (KeyValuePair<string, StreamCoalesceEntry> kv in streamCoalesceStates)
            {
                StreamCoalesceEntry e = kv.Value;
                if (e == null || (e.Pending == null && e.LastEmitStamp < staleCutoff))
                {
                    if (staleKeys == null) staleKeys = new List<string>();
                    staleKeys.Add(kv.Key);
                }
            }
            if (staleKeys != null)
            {
                for (int i = 0; i < staleKeys.Count; i++)
                    streamCoalesceStates.Remove(staleKeys[i]);
            }
        }

        int CountActiveHelpers()
        {
            lock (stateLock) { return CountActiveHelpersLocked(); }
        }

        // 单人对话也会创建一个工作记录。按实际分工统计，避免把主助手算成自己的帮手。
        int CountActiveHelpersLocked()
        {
            int count = 0;
            foreach (BotLiveState bot in botStates.Values) count += bot.HelperCount;
            return count;
        }

        void RefreshHelperBanner()
        {
            bool working, waiting, done, lastDone;
            lock (stateLock)
            {
                if (lastEmittedSnap == null || lastEmittedSnap.ActiveHelperCount == CountActiveHelpersLocked()) return;
                CollectLiveSwarmFlagsLocked(out waiting, out working, out done, out lastDone);
            }
            if (waiting) EmitSwarmSnapshot("waiting", I18n.T("有操作等你确认", "Approval needed"), "");
            else if (working) EmitSwarmSnapshot("working", I18n.T("正在处理…", "Working…"), "");
            else EmitSwarmSnapshot("idle", "", "");
        }

        string BuildHelperSummaryLocked(int cnt)
        {
            if (cnt == 0) return "";
            List<string> items = new List<string>(2);
            foreach (TaskTrack tt in activeTasks.Values)
            {
                if (tt == null || string.IsNullOrWhiteSpace(tt.Objective)) continue;
                items.Add(tt.Objective.Length > 18 ? (tt.Objective.Substring(0, 17) + "…") : tt.Objective);
                if (items.Count >= 2) break;
            }
            return items.Count > 0
                ? (I18n.T("幕后 ", "Team · ") + cnt + I18n.T(" 位帮手干活中：", " helpers working on ") + string.Join(" · ", items.ToArray()))
                : (I18n.T("幕后 ", "Team · ") + cnt + I18n.T(" 位帮手正在分工处理...", " helpers at work…"));
        }

        void EmitSwarmSnapshot(string emotion, string statusText, string bubbleText, bool quiet = false)
        {
            SwarmStatusSnapshot snap;
            lock (stateLock)
            {
                int helpers = CountActiveHelpersLocked();
                snap = new SwarmStatusSnapshot
                {
                    Emotion = emotion ?? "idle",
                    StatusText = statusText ?? "",
                    BubbleText = quiet ? "" : (bubbleText ?? ""),
                    Quiet = quiet,
                    ActiveHelperCount = helpers,
                    HelperSummary = BuildHelperSummaryLocked(helpers),
                    PendingApprovalCount = pendingApprovals.Count
                };
                if (lastEmittedSnap != null &&
                    lastEmittedSnap.Quiet == snap.Quiet &&
                    lastEmittedSnap.Emotion == snap.Emotion &&
                    lastEmittedSnap.StatusText == snap.StatusText &&
                    lastEmittedSnap.BubbleText == snap.BubbleText &&
                    lastEmittedSnap.ActiveHelperCount == snap.ActiveHelperCount &&
                    lastEmittedSnap.HelperSummary == snap.HelperSummary &&
                    lastEmittedSnap.PendingApprovalCount == snap.PendingApprovalCount)
                {
                    return;
                }
                lastEmittedSnap = snap;
            }
            SafeInvoke(SwarmStatusChanged, snap);
        }

        void EmitLeadersChangedNow()
        {
            if (disposed) return;
            lock (emitLock) { emitLeadersPending = false; }
            SafeInvoke(LeadersChanged);
        }

        static void SafeInvoke(Action cb) { if (cb != null) { try { cb(); } catch { } } }
        static void SafeInvoke<T>(Action<T> cb, T a) { if (cb != null) { try { cb(a); } catch { } } }
        static void SafeInvoke<T1, T2>(Action<T1, T2> cb, T1 a1, T2 a2) { if (cb != null) { try { cb(a1, a2); } catch { } } }
        static void SafeInvoke<T1, T2, T3>(Action<T1, T2, T3> cb, T1 a1, T2 a2, T3 a3) { if (cb != null) { try { cb(a1, a2, a3); } catch { } } }
        static void SafeInvoke<T1, T2, T3, T4>(Action<T1, T2, T3, T4> cb, T1 a1, T2 a2, T3 a3, T4 a4) { if (cb != null) { try { cb(a1, a2, a3, a4); } catch { } } }

        // ── Bot State Helpers (all *Locked require stateLock) ─────────────────

        string GetBotNameLocked(string botId)
        {
            LeaderBotView b;
            return (!string.IsNullOrEmpty(botId) && allBots.TryGetValue(botId, out b)) ? b.Name : I18n.T("小蜜", "Honey");
        }

        string ResolveBotIdByConvLocked(string convId)
        {
            string bid;
            return (!string.IsNullOrEmpty(convId) && convToBot.TryGetValue(convId, out bid) && !string.IsNullOrEmpty(bid)) ? bid : activeBotId;
        }

        BotLiveState EnsureBotStateLocked(string botId)
        {
            BotLiveState st;
            if (!botStates.TryGetValue(botId, out st))
            {
                st = new BotLiveState();
                botStates[botId] = st;
            }
            return st;
        }

        bool SetBotStateLocked(string botId, PetWorkState workState, string statusText)
        {
            if (string.IsNullOrEmpty(botId)) return false;
            string txt = statusText ?? "";
            BotLiveState st = EnsureBotStateLocked(botId);
            bool unchanged = (st.WorkState == workState && st.StatusText == txt);
            st.WorkState = workState;
            st.StatusText = txt;
            if (workState == PetWorkState.Done)
            {
                int clearMs = DoneAutoClearMs;
                if (clearMs < 1) clearMs = 1;
                st.DoneExpiresTicks = DateTime.UtcNow.AddMilliseconds(clearMs).Ticks;
                RescheduleDoneClearTimerLocked();
            }
            else if (st.DoneExpiresTicks != 0)
            {
                st.DoneExpiresTicks = 0;
                RescheduleDoneClearTimerLocked();
            }
            return !unchanged;
        }

        void RescheduleDoneClearTimerLocked()
        {
            if (disposed || doneClearTimer == null) return;
            long earliestTicks = long.MaxValue;
            foreach (BotLiveState st in botStates.Values)
            {
                if (st != null && st.WorkState == PetWorkState.Done && st.DoneExpiresTicks > 0 && st.DoneExpiresTicks < earliestTicks)
                    earliestTicks = st.DoneExpiresTicks;
            }
            foreach (DateTime untilUtc in peerSendUntilUtc.Values)
            {
                long ticks = untilUtc.Ticks;
                if (ticks > 0 && ticks < earliestTicks)
                    earliestTicks = ticks;
            }
            if (earliestTicks == long.MaxValue)
            {
                try { doneClearTimer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
                return;
            }
            long remTicks = earliestTicks - DateTime.UtcNow.Ticks;
            int dueMs;
            if (remTicks <= 0) dueMs = 1;
            else
            {
                long ms = (remTicks + TimeSpan.TicksPerMillisecond - 1) / TimeSpan.TicksPerMillisecond;
                dueMs = ms > int.MaxValue ? int.MaxValue : (int)ms;
                if (dueMs < 1) dueMs = 1;
            }
            try { doneClearTimer.Change(dueMs, Timeout.Infinite); } catch { }
        }

        void CollectLiveSwarmFlagsLocked(out bool hasWaiting, out bool hasWorking, out bool hasDone, out bool lastWasDone)
        {
            hasWaiting = pendingApprovals.Count > 0 || pendingCollaborations.Count > 0;
            hasWorking = activeTasks.Count > 0 || activeWorks.Count > 0;
            hasDone = false;
            foreach (BotLiveState st in botStates.Values)
            {
                if (st == null) continue;
                if (st.WorkState == PetWorkState.Waiting) hasWaiting = true;
                else if (st.WorkState == PetWorkState.Typing || st.WorkState == PetWorkState.Searching) hasWorking = true;
                else if (st.WorkState == PetWorkState.Done) hasDone = true;
            }
            lastWasDone = (lastEmittedSnap != null && lastEmittedSnap.Emotion == "done");
        }

        void RefreshSwarmSnapshotAfterDoneClear(bool hasWaiting, bool hasWorking, bool hasDone, bool lastWasDone)
        {
            if (disposed) return;
            if (!hasWaiting && !hasWorking && !hasDone)
                EmitSwarmSnapshot("idle", "", "");
            else if (lastWasDone && hasWorking && !hasWaiting)
                EmitSwarmSnapshot("working", I18n.T("后台仍在处理中...", "Still working…"), "");
            else if (lastWasDone && hasWaiting)
                EmitSwarmSnapshot("waiting", I18n.T("有操作等你确认", "Approval needed"), "");
        }

        void OnDoneClearTimerTick(object unused)
        {
            if (disposed) return;
            bool clearedDone = false;
            bool clearedPeerSend = false;
            bool hasWaiting = false, hasWorking = false, hasDone = false, lastWasDone = false;
            lock (stateLock)
            {
                if (disposed) return;
                DateTime nowUtc = DateTime.UtcNow;
                long nowTicks = nowUtc.Ticks;
                foreach (BotLiveState st in botStates.Values)
                {
                    if (st != null && st.WorkState == PetWorkState.Done && st.DoneExpiresTicks > 0 && nowTicks >= st.DoneExpiresTicks)
                    {
                        st.WorkState = PetWorkState.None;
                        st.DoneExpiresTicks = 0;
                        st.StatusText = "";
                        clearedDone = true;
                    }
                }
                if (peerSendUntilUtc.Count > 0)
                {
                    List<string> expiredSendBots = null;
                    foreach (KeyValuePair<string, DateTime> kv in peerSendUntilUtc)
                    {
                        if (nowUtc >= kv.Value)
                        {
                            if (expiredSendBots == null) expiredSendBots = new List<string>();
                            expiredSendBots.Add(kv.Key);
                        }
                    }
                    if (expiredSendBots != null)
                    {
                        for (int i = 0; i < expiredSendBots.Count; i++)
                            peerSendUntilUtc.Remove(expiredSendBots[i]);
                        clearedPeerSend = true;
                    }
                }
                RescheduleDoneClearTimerLocked();
                if (clearedDone)
                    CollectLiveSwarmFlagsLocked(out hasWaiting, out hasWorking, out hasDone, out lastWasDone);
            }
            if ((!clearedDone && !clearedPeerSend) || disposed) return;
            SafeInvoke(BotStatesChanged);
            if (clearedDone)
                RefreshSwarmSnapshotAfterDoneClear(hasWaiting, hasWorking, hasDone, lastWasDone);
        }

        bool SetBotStateIfNoWaitLocked(string botId, PetWorkState workState, string statusText)
        {
            return !string.IsNullOrEmpty(botId) && !HasPendingWaitForBotLocked(botId) && SetBotStateLocked(botId, workState, statusText);
        }

        bool HasPendingWaitForBotLocked(string botId)
        {
            if (string.IsNullOrEmpty(botId)) return false;
            foreach (AssistantApprovalView ap in pendingApprovals.Values)
                if (ap != null && ap.BotId == botId) return true;
            foreach (CollaborationCardView cc in pendingCollaborations.Values)
                if (cc != null && cc.FromBotId == botId) return true;
            return false;
        }

        bool UpdateBotStateFromTaskLocked(string botId, string taskStatus, string objective)
        {
            if (string.IsNullOrEmpty(botId)) return false;
            string shortObj = string.IsNullOrWhiteSpace(objective)
                ? ""
                : (objective.Length > 12 ? (objective.Substring(0, 11) + "…") : objective);
            if (taskStatus == "running" || taskStatus == "queued" || taskStatus == "handoff")
            {
                BotLiveState st = EnsureBotStateLocked(botId);
                PetWorkState targetState = (st.WorkState == PetWorkState.Searching || st.WorkState == PetWorkState.Waiting)
                    ? st.WorkState : PetWorkState.Typing;
                return SetBotStateLocked(botId, targetState, string.IsNullOrEmpty(shortObj) ? I18n.T("正在动手干活", "Working") : (I18n.T("干活中：", "Working on ") + shortObj));
            }
            if (taskStatus == "waiting_approval") return SetBotStateLocked(botId, PetWorkState.Waiting, I18n.T("等你确认操作", "Waiting for approval"));
            if (taskStatus == "waiting_owner") return SetBotStateLocked(botId, PetWorkState.Waiting, I18n.T("等你验收", "Awaiting review"));
            if (taskStatus == "awaiting_acceptance") return SetBotStateLocked(botId, PetWorkState.Typing, I18n.T("等待上级助理验收", "Awaiting lead review"));
            if (taskStatus == "completed") return SetBotStateIfNoWaitLocked(botId, PetWorkState.Done, I18n.T("完成啦", "Done!"));
            if (taskStatus == "failed" || taskStatus == "cancelled" || taskStatus == "rejected" || taskStatus == "stopped" || taskStatus == "paused")
                return SetBotStateIfNoWaitLocked(botId, PetWorkState.None, "");
            return false;
        }

        bool RecomputeAllBotHelperCountsLocked()
        {
            Dictionary<string, int> counts = new Dictionary<string, int>(StringComparer.Ordinal);
            foreach (TaskTrack tt in activeTasks.Values)
            {
                if (tt == null || string.IsNullOrEmpty(tt.FromBotId) || tt.FromBotId == tt.ToBotId) continue;
                int cur;
                counts.TryGetValue(tt.FromBotId, out cur);
                counts[tt.FromBotId] = cur + 1;
            }
            foreach (WorkTrack wt in activeWorks.Values)
            {
                if (wt == null || string.IsNullOrEmpty(wt.LeadBotId)) continue;
                int extra = Math.Max(0, wt.OwnerBotIds.Count - 1);
                if (extra <= 0) continue;
                int cur;
                counts.TryGetValue(wt.LeadBotId, out cur);
                if (extra > cur) counts[wt.LeadBotId] = extra;
            }

            bool changed = false;
            foreach (KeyValuePair<string, BotLiveState> kv in botStates)
            {
                int next;
                counts.TryGetValue(kv.Key, out next);
                if (kv.Value.HelperCount != next) { kv.Value.HelperCount = next; changed = true; }
            }
            foreach (KeyValuePair<string, int> kv in counts)
            {
                if (!botStates.ContainsKey(kv.Key) && kv.Value > 0)
                {
                    EnsureBotStateLocked(kv.Key).HelperCount = kv.Value;
                    changed = true;
                }
            }
            return changed;
        }

        void RestoreWaitingOwnerTasks(int generation)
        {
            // 启动快照中只有操作审批和协作申请。验收单另查一次，不轮询，也不阻塞首屏。
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (disposed || !IsCurrentGeneration(generation)) return;
                    JsonValue tasks = InvokeSync("task.list", JsonValue.Object().Set("status", "waiting_owner"), 12000);
                    if (tasks == null || tasks.Kind != JsonKind.Array) return;
                    foreach (JsonValue task in tasks.ArrVal)
                    {
                        if (disposed || !IsCurrentGeneration(generation)) return;
                        if (task == null || task.GetString("status") != "waiting_owner" || string.IsNullOrEmpty(task.GetString("id"))) continue;
                        HandleTaskUpserted(JsonValue.Object().Set("task", task));
                    }
                }
                catch (Exception ex) { System.Diagnostics.Trace.WriteLine(I18n.T("未能恢复待验收任务 ", "Couldn’t restore the pending review for ") + ex.GetType().Name); }
            });
        }

        void FetchAndEmitAcceptanceCardAsync(string taskId, string fallbackBotId, string fallbackObjective, string fallbackSummary)
        {
            int generation = engineGeneration;
            ThreadPool.QueueUserWorkItem(delegate
            {
                if (disposed || !IsCurrentGeneration(generation)) return;
                AcceptanceCardView card = new AcceptanceCardView
                {
                    TaskId = taskId,
                    BotId = fallbackBotId ?? "",
                    BotName = GetBotName(fallbackBotId),
                    Objective = fallbackObjective ?? I18n.T("一项分工任务", "Assignment"),
                    Summary = string.IsNullOrWhiteSpace(fallbackSummary) ? I18n.T("任务已提交结果，请你验收确认。", "A result is ready. Review it before accepting.") : fallbackSummary
                };
                try
                {
                    JsonValue detail = InvokeSync("task.get", JsonValue.Object().Set("taskId", taskId), 10000);
                    JsonValue rec = detail != null ? detail.GetObject("task") : null;
                    if (rec != null)
                    {
                        if (rec.GetString("status") != "waiting_owner")
                        {
                            if (!IsCurrentGeneration(generation)) return;
                            lock (stateLock) surfacedAcceptanceStatus.Remove(taskId);
                            SafeInvoke(AcceptanceClosed, taskId);
                            return;
                        }
                        JsonValue env = rec.GetObject("envelope");
                        if (env != null)
                        {
                            string toId = env.GetString("toBeeId");
                            if (!string.IsNullOrEmpty(toId)) { card.BotId = toId; card.BotName = GetBotName(toId); }
                            string obj = env.GetString("objective");
                            if (!string.IsNullOrEmpty(obj)) card.Objective = obj;
                        }
                        JsonValue res = rec.GetObject("result");
                        if (res != null)
                        {
                            StringBuilder sb = new StringBuilder();
                            string conc = res.GetString("conclusion");
                            if (!string.IsNullOrEmpty(conc)) sb.AppendLine(conc);
                            string q = res.GetString("ownerQuestion");
                            if (!string.IsNullOrEmpty(q)) sb.AppendLine(I18n.T("需要你拍板：", "Your decision — ") + q);

                            List<string> items = res.GetStringList("completedItems");
                            if (items.Count > 0)
                            {
                                sb.AppendLine(I18n.T("已完成内容：", "Completed work — "));
                                for (int i = 0; i < items.Count && i < 6; i++) sb.AppendLine("• " + items[i]);
                            }
                            if (sb.Length > 0) card.Summary = sb.ToString().Trim();
                            card.ArtifactPaths.AddRange(res.GetStringList("createdArtifacts"));
                        }
                    }
                }
                catch { }
                if (!IsCurrentGeneration(generation)) return;
                lock (stateLock)
                    if (disposed || !surfacedAcceptanceStatus.ContainsKey(taskId)) return;
                SafeInvoke(AcceptanceRequested, card);
            });
        }

        // ── JSON View Parsers & Emotion Mapping ───────────────────────────────

        CollaborationCardView ParseCollaborationCardLocked(JsonValue intent)
        {
            if (intent == null || intent.Kind != JsonKind.Object) return null;
            string id = intent.GetString("id");
            if (string.IsNullOrEmpty(id)) return null;

            CollaborationCardView v = new CollaborationCardView
            {
                Id = id,
                FromBotId = intent.GetString("fromBotId")
            };
            v.FromBotName = GetBotNameLocked(v.FromBotId);

            JsonValue draft = intent.GetObject("draft");
            string kind = draft != null ? draft.GetString("kind") : "";
            v.Kind = kind;

            StringBuilder det = new StringBuilder();
            if (kind == "hire")
            {
                string sugName = draft.GetString("suggestedName", I18n.T("新帮手", "New helper"));
                string role = draft.GetString("role", I18n.T("协作帮手", "Team helper"));
                string reason = draft.GetString("reason", "");
                v.Title = I18n.T("想新招一位帮手：「", "Add a helper “") + sugName + I18n.T("」", "”");
                v.Summary = string.IsNullOrEmpty(role) ? reason : role;
                det.AppendLine(I18n.T("拟招名字：", "Name — ") + sugName);
                det.AppendLine(I18n.T("负责工作：", "Role — ") + role);
                if (!string.IsNullOrEmpty(reason)) det.AppendLine(I18n.T("为什么要招：", "Reason — ") + reason);
            }
            else if (kind == "section")
            {
                string name = draft.GetString("name", I18n.T("协作小组", "Team"));
                string leadId = draft.GetString("leadBotId");
                string purpose = draft.GetString("purpose", "");
                List<string> memIds = draft.GetStringList("memberBotIds");
                string[] memNames = new string[memIds.Count];
                for (int i = 0; i < memIds.Count; i++) memNames[i] = GetBotNameLocked(memIds[i]);
                v.Title = I18n.T("想把同事编成小组：「", "Create a group “") + name + I18n.T("」", "”");
                v.Summary = string.IsNullOrEmpty(purpose) ? (I18n.T("总管：", "Lead — ") + GetBotNameLocked(leadId)) : purpose;
                det.AppendLine(I18n.T("小组名称：", "Group — ") + name);
                if (!string.IsNullOrEmpty(leadId)) det.AppendLine(I18n.T("总管负责：", "Lead role — ") + GetBotNameLocked(leadId));
                if (memNames.Length > 0) det.AppendLine(I18n.T("组内成员：", "Members — ") + string.Join(I18n.T("、", ", "), memNames));
                if (!string.IsNullOrEmpty(purpose)) det.AppendLine(I18n.T("编组目的：", "Purpose — ") + purpose);
            }
            else if (kind == "delegate")
            {
                string toName = GetBotNameLocked(draft.GetString("toBotId"));
                string objective = draft.GetString("objective", I18n.T("协助完成一项任务", "Help with a task"));
                string bg = draft.GetString("background", "");
                string expected = draft.GetString("expectedOutput", "");
                v.Title = I18n.T("想把这件活派给「", "Assign to “") + toName + I18n.T("」", "”");
                v.Summary = objective;
                det.AppendLine(I18n.T("接手同事：", "Assignee — ") + toName);
                det.AppendLine(I18n.T("任务目标：", "Goal — ") + objective);
                if (!string.IsNullOrEmpty(bg)) det.AppendLine(I18n.T("背景说明：", "Context — ") + bg);
                if (!string.IsNullOrEmpty(expected)) det.AppendLine(I18n.T("预期产出：", "Expected result — ") + expected);
            }
            else
            {
                v.Kind = string.IsNullOrEmpty(kind) ? "delegate" : kind;
                v.Title = I18n.T("有一项团队协作想请你点头", "Team approval needed");
                v.Summary = I18n.T("确认后助理会按计划推进", "Approve to let the assistant continue.");
                det.AppendLine(I18n.T("发起助理：", "Requested by — ") + v.FromBotName);
            }

            v.Detail = det.ToString().Trim();
            return v;
        }

        static PetWorkState MapEmotionToWorkState(string emo)
        {
            if (emo == "waiting") return PetWorkState.Waiting;
            if (emo == "searching") return PetWorkState.Searching;
            if (emo == "thinking" || emo == "working" || emo == "writing") return PetWorkState.Typing;
            if (emo == "done") return PetWorkState.Done;
            return PetWorkState.None;
        }

        static string DeriveShortBotStatus(AssistantMessageView mv, string emo)
        {
            if (emo == "waiting") return I18n.T("等你确认操作", "Waiting for approval");
            if (emo == "searching") return string.IsNullOrEmpty(mv.ActiveToolTitle) ? I18n.T("查资料中...", "Researching…") : (I18n.T("查资料：", "Looking up ") + CompactOneLine(mv.ActiveToolTitle, 10));
            if (emo == "working") return string.IsNullOrEmpty(mv.ActiveToolTitle) ? I18n.T("动手干活中...", "Working…") : (I18n.T("干活：", "Running ") + CompactOneLine(mv.ActiveToolTitle, 10));
            if (emo == "writing") return I18n.T("写回复中...", "Writing…");
            if (emo == "thinking") return I18n.T("思考安排中...", "Thinking…");
            if (emo == "done") return I18n.T("已完成", "Done");
            if (emo == "error") return I18n.T("遇到小问题", "Problem");
            return "";
        }

        LeaderBotView ParseBot(JsonValue b)
        {
            if (b == null || b.Kind != JsonKind.Object) return null;
            LeaderBotView bot = new LeaderBotView
            {
                Id = b.GetString("id"),
                Name = b.GetString("name", I18n.T("小蜜", "Honey")),
                Role = b.GetString("role", I18n.T("私人助理总管", "Personal assistant")),
                IsPaused = b.GetString("executionStatus") == "paused",
                IsTempSpecialist = b.GetBool("isTempSpecialist", false),
                IsCreator = b.GetString("rosterRole") == "creator",
                IsArchived = b.GetBool("archived", false),
                IsSidebarHidden = b.GetBool("sidebarHidden", false),
                SquadSeat = b.GetString("squadSeat"),
                DirectorMode = b.GetBool("directorMode", true)
            };
            lock (stateLock) { MatchDefaultLocked(bot); }
            return bot;
        }

        AssistantApprovalView ParseApprovalLocked(JsonValue a)
        {
            if (a == null || a.Kind != JsonKind.Object) return null;
            AssistantApprovalView v = new AssistantApprovalView
            {
                Automatic = IsAutomaticTurn(a.GetString("conversationId")),
                ConversationId = a.GetString("conversationId"),
                Id = a.GetString("id"),
                BotId = a.GetString("botId"),
                ToolName = a.GetString("toolName"),
                ActionClass = a.GetString("actionClass", "change")
            };
            v.BotName = GetBotNameLocked(v.BotId);
            v.ToolTitle = a.GetString("toolTitle", v.ToolName);
            v.Summary = a.GetString("summary", v.ToolTitle);

            StringBuilder det = new StringBuilder();
            if (!string.IsNullOrEmpty(v.ToolTitle)) det.AppendLine(I18n.T("操作类型：", "Action — ") + v.ToolTitle);
            string reason = a.GetString("reason");
            if (!string.IsNullOrEmpty(reason)) det.AppendLine(I18n.T("原因说明：", "Reason — ") + reason);
            JsonValue args = a.Get("args");
            if (args != null && args.Kind != JsonKind.Null)
            {
                string raw = args.ToJson();
                det.AppendLine(I18n.T("详情参数：", "Details — ") + (raw.Length > 500 ? (raw.Substring(0, 500) + "...") : raw));
            }
            v.Detail = det.ToString().Trim();
            v.RequiresHold = (v.ActionClass == "delete") ||
                             string.Equals(v.ToolName, "shell_run", StringComparison.OrdinalIgnoreCase) ||
                             a.GetBool("irrevocable", false);
            return v;
        }

        static bool IsInternalMessage(JsonValue m)
        {
            if (m == null || m.Kind != JsonKind.Object) return false;
            JsonValue iv = m.Get("internal");
            if (iv == null || iv.Kind == JsonKind.Null) return false;
            if (iv.Kind == JsonKind.Bool) return iv.BoolVal;
            if (iv.Kind == JsonKind.String) return !string.IsNullOrWhiteSpace(iv.StrVal);
            return true;
        }

        static bool IsDisplayableChatMessage(AssistantMessageView mv)
        {
            if (mv == null) return false;
            if (mv.Role != "user" && mv.Role != "assistant") return false;
            bool hasContent = !string.IsNullOrWhiteSpace(mv.Text) ||
                              !string.IsNullOrEmpty(mv.ActiveToolTitle) ||
                              !string.IsNullOrEmpty(mv.ErrorText) ||
                              !string.IsNullOrEmpty(mv.TeamPartType) ||
                              mv.ArtifactTitles.Count > 0;
            if (hasContent) return true;
            return mv.Role == "assistant" &&
                   (mv.Status == "queued" || mv.Status == "thinking" || mv.Status == "streaming" ||
                    mv.Status == "tool_running" || mv.Status == "awaiting_approval");
        }

        static string FormatMessageTimestamp(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string trimmed = raw.Trim();
            DateTimeOffset dto;
            if (DateTimeOffset.TryParse(trimmed, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out dto))
            {
                DateTime local = dto.ToLocalTime().DateTime;
                return local.Date == DateTime.Today
                    ? local.ToString("HH:mm", CultureInfo.InvariantCulture)
                    : local.ToString("MM-dd HH:mm", CultureInfo.InvariantCulture);
            }
            return trimmed;
        }

        internal static AssistantMessageView ParseMessage(string convId, JsonValue m)
        {
            if (m == null || m.Kind != JsonKind.Object) return null;
            string msgBotId = m.GetString("botId");
            if (string.IsNullOrEmpty(msgBotId)) msgBotId = m.GetString("recipientId");
            string rawTs = m.GetString("createdAt");
            if (string.IsNullOrEmpty(rawTs)) rawTs = m.GetString("updatedAt");

            AssistantMessageView v = new AssistantMessageView
            {
                Id = m.GetString("id"),
                ConversationId = string.IsNullOrEmpty(convId) ? m.GetString("conversationId") : convId,
                BotId = msgBotId,
                Automatic = m.GetBool("unattended", false) && !m.GetBool("fromOwner", false),
                Role = m.GetString("role", "assistant"),
                Status = m.GetString("status", "done"),
                CreatedAt = rawTs
            };

            StringBuilder textSb = new StringBuilder();
            bool afterNote = false;
            var route = I18n.English && v.Role == "assistant" ? m.GetObject("modelRoute") : null;
            bool englishDemo = route != null && route.GetString("providerId") == "mock";
            List<JsonValue> parts = m.GetArray("parts");
            if (parts != null)
            {
                for (int i = 0; i < parts.Count; i++)
                {
                    JsonValue p = parts[i];
                    if (p == null) continue;
                    switch (p.GetString("type"))
                    {
                        case "text":
                            string t = p.GetString("text");
                            if (englishDemo) t = DemoLine(t);
                            if (!string.IsNullOrEmpty(t))
                            {
                                if (afterNote) textSb.Append("\n\n");
                                afterNote = false;
                                textSb.Append(t);
                            }
                            break;
                        case "note":
                            // 引擎将详细答复、附件未读取等提示单独存为 note。只展示给用户的段落。
                            string note = p.GetString("text").Trim();
                            string tone = p.GetString("tone");
                            bool warning = tone == "warning" || tone == "error";
                            if (v.Role != "assistant" || note.Length == 0) break;
                            if (note.StartsWith("在演示模式下，我只能给出固定脚本的回答", StringComparison.Ordinal) &&
                                note.Contains("在输入框上方粘一次大脑钥匙"))
                                note = I18n.T("这是演示回复。要获得针对问题的回答，请通过「连接模型」测试并启用服务。密钥只填在设置中。", "This is a demo reply. Open Model settings to test and enable a provider for live answers. Only enter API keys in Settings.");
                            if (warning) v.HasWarning = true;
                            if (textSb.Length > 0) textSb.Append("\n\n");
                            if (warning) textSb.Append(I18n.T("【注意】", "[Note] "));
                            textSb.Append(note);
                            afterNote = true;
                            break;
                        case "attachment":
                            string attName = p.GetString("name", p.GetString("title", I18n.T("附件", "Attachments")));
                            string attPath = p.GetString("path", "");
                            if (!string.IsNullOrEmpty(attName) || !string.IsNullOrEmpty(attPath))
                            {
                                v.ArtifactTitles.Add(attName);
                                v.ArtifactPaths.Add(attPath);
                            }
                            break;
                        case "tool_call":
                            JsonValue call = p.GetObject("call");
                            if (call != null)
                            {
                                string cst = call.GetString("status");
                                if (cst == "running" || cst == "pending" || cst == "awaiting_approval")
                                {
                                    v.ActiveToolName = call.GetString("name");
                                    v.ActiveToolTitle = call.GetString("title", v.ActiveToolName);
                                }
                            }
                            break;
                        case "artifact":
                            JsonValue art = p.GetObject("artifact");
                            if (art != null)
                            {
                                v.ArtifactTitles.Add(art.GetString("title", art.GetString("name", I18n.T("生成的文件", "Generated file"))));
                                v.ArtifactPaths.Add(art.GetString("path", ""));
                            }
                            break;
                        case "error":
                            v.ErrorText = p.GetString("message", I18n.T("执行遇到问题", "Run failed"));
                            break;
                        case "topic_gate":
                            if (p.GetString("status") == "pending") v.PendingTopicGatePartId = p.GetString("id");
                            break;
                        case "team_handoff":
                            v.TeamPartType = "team_handoff";
                            v.TeamPartId = p.GetString("id");
                            v.TeamHandoffId = p.GetString("handoffId");
                            v.TeamPartDir = p.GetString("dir");
                            v.TeamPeerName = p.GetString("peerName");
                            v.TeamPartRisk = p.GetString("risk");
                            string handoffText = p.GetString("text");
                            if (textSb.Length == 0 && !string.IsNullOrEmpty(handoffText))
                                textSb.Append(handoffText);
                            break;
                        case "team_admit":
                            v.TeamPartType = "team_admit";
                            v.TeamPartId = p.GetString("id");
                            v.TeamMemberId = p.GetString("memberId");
                            v.TeamPeerName = p.GetString("name");
                            if (textSb.Length == 0)
                                textSb.Append(string.IsNullOrEmpty(v.TeamPeerName)
                                    ? I18n.T("有新成员申请加入团体", "New request to join the team")
                                    : (I18n.T("「", "“") + v.TeamPeerName + I18n.T("」申请加入团体", "” wants to join the team")));
                            break;
                        case "team_join":
                            v.TeamPartType = "team_join";
                            v.TeamPartId = p.GetString("id");
                            v.TeamPartCode = p.GetString("code");
                            v.TeamPeerName = p.GetString("name");
                            v.TeamPartDir = p.GetString("status");
                            if (textSb.Length == 0)
                                textSb.Append(string.IsNullOrEmpty(v.TeamPartCode)
                                    ? I18n.T("加入团体邀请", "Team invitation")
                                    : (I18n.T("加入团体邀请码：", "Invite code — ") + v.TeamPartCode));
                            break;
                        case "team_open":
                            v.TeamPartType = "team_open";
                            v.TeamPartId = p.GetString("id");
                            string saidText = p.GetString("said");
                            if (textSb.Length == 0)
                                textSb.Append(string.IsNullOrEmpty(saidText) ? I18n.T("开启新团体", "Start a team") : saidText);
                            break;
                    }
                }
            }
            v.Text = textSb.ToString();
            return v;
        }

        // ── 4-Tier A2A State Helpers & DTO Parsers ────────────────────────────

        bool ComputeIsAnyWorkActiveLocked()
        {
            if (activeTurnConvs.Count > 0 || activeTasks.Count > 0 || activeWorks.Count > 0 || activeDelegatedLeases.Count > 0)
                return true;
            foreach (BotLiveState st in botStates.Values)
            {
                if (st != null && (st.WorkState == PetWorkState.Typing || st.WorkState == PetWorkState.Searching))
                    return true;
            }
            return false;
        }

        void CheckAndEmitBusyRunStateChanged()
        {
            if (disposed) return;
            bool changed = false;
            bool nowBusy = false;
            lock (stateLock)
            {
                nowBusy = ComputeIsAnyWorkActiveLocked();
                if (nowBusy != lastBusyRunState)
                {
                    lastBusyRunState = nowBusy;
                    changed = true;
                }
            }
            if (changed) SafeInvoke(BusyRunStateChanged, nowBusy);
        }

        string ResolvePeerTargetBotIdLocked(string preferredBotId)
        {
            if (!string.IsNullOrWhiteSpace(preferredBotId)) return preferredBotId.Trim();
            if (!string.IsNullOrEmpty(secretaryBotId)) return secretaryBotId;
            if (!string.IsNullOrEmpty(activeBotId)) return activeBotId;
            foreach (LeaderBotView b in allBots.Values)
            {
                if (b != null && !string.IsNullOrEmpty(b.Id) && !b.IsArchived && !b.IsSidebarHidden)
                    return b.Id;
            }
            foreach (string id in allBots.Keys)
            {
                if (!string.IsNullOrEmpty(id)) return id;
            }
            return "";
        }

        void AddPeerPingKeyLocked(string botId, string key, string label)
        {
            if (string.IsNullOrEmpty(botId) || string.IsNullOrEmpty(key)) return;
            HashSet<string> keys;
            if (!activePeerPingKeys.TryGetValue(botId, out keys) || keys == null)
            {
                keys = new HashSet<string>(StringComparer.Ordinal);
                activePeerPingKeys[botId] = keys;
            }
            keys.Add(key);
            peerPingBots.Add(botId);
            if (!string.IsNullOrEmpty(label))
                peerPingLabels[botId] = label;
        }

        bool RemovePeerPingKeyLocked(string botId, string key)
        {
            if (string.IsNullOrEmpty(botId) || string.IsNullOrEmpty(key)) return false;
            HashSet<string> keys;
            if (!activePeerPingKeys.TryGetValue(botId, out keys) || keys == null) return false;
            if (!keys.Remove(key)) return false;
            if (keys.Count == 0)
            {
                activePeerPingKeys.Remove(botId);
                peerPingBots.Remove(botId);
                peerPingLabels.Remove(botId);
                return true;
            }
            return false;
        }

        bool RemovePeerPingKeysByPrefixLocked(string prefix)
        {
            if (string.IsNullOrEmpty(prefix) || activePeerPingKeys.Count == 0) return false;
            bool clearedBot = false;
            List<string> emptyBots = null;
            foreach (KeyValuePair<string, HashSet<string>> kv in activePeerPingKeys)
            {
                HashSet<string> keys = kv.Value;
                if (keys == null || keys.Count == 0) continue;
                List<string> toRemove = null;
                foreach (string k in keys)
                {
                    if (k.StartsWith(prefix, StringComparison.Ordinal))
                    {
                        if (toRemove == null) toRemove = new List<string>();
                        toRemove.Add(k);
                    }
                }
                if (toRemove != null)
                {
                    for (int i = 0; i < toRemove.Count; i++) keys.Remove(toRemove[i]);
                    if (keys.Count == 0)
                    {
                        if (emptyBots == null) emptyBots = new List<string>();
                        emptyBots.Add(kv.Key);
                    }
                }
            }
            if (emptyBots != null)
            {
                for (int i = 0; i < emptyBots.Count; i++)
                {
                    string bid = emptyBots[i];
                    activePeerPingKeys.Remove(bid);
                    if (peerPingBots.Remove(bid)) clearedBot = true;
                    peerPingLabels.Remove(bid);
                }
            }
            return clearedBot;
        }

        void ProcessTeamStateEffects(TeamStateDto dto, JsonValue rawTeamObj, bool isBootstrap)
        {
            if (dto == null) return;

            List<PeerContactAlertDto> newAlerts = null;
            List<string> outgoingSummaries = null;
            bool statesChanged = false;
            string pulseTargetBot = "";

            HashSet<string> currentPendingTeamKeys = new HashSet<string>(StringComparer.Ordinal);
            List<JsonValue> unseenMsgLogs = new List<JsonValue>();
            if (rawTeamObj != null && rawTeamObj.Kind == JsonKind.Object)
            {
                JsonValue drawer = rawTeamObj.GetObject("drawer");
                List<JsonValue> logs = drawer != null ? drawer.GetArray("log") : null;
                if (logs != null)
                {
                    for (int i = 0; i < logs.Count; i++)
                    {
                        JsonValue lg = logs[i];
                        if (lg == null || lg.Kind != JsonKind.Object) continue;
                        if (lg.GetString("dir") == "in" && lg.GetString("kind") == "message" && !lg.GetBool("seen", false))
                        {
                            string lid = lg.GetString("id");
                            if (!string.IsNullOrEmpty(lid))
                            {
                                currentPendingTeamKeys.Add("team_message:" + lid);
                                unseenMsgLogs.Add(lg);
                            }
                        }
                    }
                }
                List<JsonValue> rawHandoffs = rawTeamObj.GetArray("handoffs");
                if (rawHandoffs != null)
                {
                    lock (stateLock)
                    {
                        for (int i = 0; i < rawHandoffs.Count; i++)
                        {
                            JsonValue rh = rawHandoffs[i];
                            if (rh == null || rh.Kind != JsonKind.Object) continue;
                            string hid = rh.GetString("id");
                            JsonValue wp = rh.GetObject("workPackage");
                            string ch = wp != null ? wp.GetString("contentHash") : "";
                            if (!string.IsNullOrEmpty(hid) && !string.IsNullOrEmpty(ch))
                                teamHandoffContentHashes[hid] = ch;
                        }
                    }
                }
            }

            for (int i = 0; i < dto.Handoffs.Count; i++)
            {
                TeamHandoffItemDto h = dto.Handoffs[i];
                if (h != null && h.Dir == "in" && h.Status == "waiting" && !string.IsNullOrEmpty(h.Id))
                    currentPendingTeamKeys.Add("team_handoff:" + h.Id);
            }
            for (int i = 0; i < dto.JoinRequests.Count; i++)
            {
                TeamJoinReqDto jr = dto.JoinRequests[i];
                if (jr != null && !string.IsNullOrEmpty(jr.Id))
                    currentPendingTeamKeys.Add("team_admit:" + jr.Id);
            }

            lock (stateLock)
            {
                string targetBot = ResolvePeerTargetBotIdLocked(null);
                pulseTargetBot = targetBot;

                // Auto-clear any team PeerPing keys that are no longer pending
                List<string> emptyBots = null;
                foreach (KeyValuePair<string, HashSet<string>> kv in activePeerPingKeys)
                {
                    HashSet<string> keys = kv.Value;
                    if (keys == null || keys.Count == 0) continue;
                    List<string> stale = null;
                    foreach (string k in keys)
                    {
                        bool isTeamKey = k.StartsWith("team_handoff:", StringComparison.Ordinal) ||
                                         k.StartsWith("team_admit:", StringComparison.Ordinal) ||
                                         k.StartsWith("team_message:", StringComparison.Ordinal);
                        if (isTeamKey && !currentPendingTeamKeys.Contains(k))
                        {
                            if (stale == null) stale = new List<string>();
                            stale.Add(k);
                        }
                    }
                    if (stale != null)
                    {
                        for (int i = 0; i < stale.Count; i++) keys.Remove(stale[i]);
                        if (keys.Count == 0)
                        {
                            if (emptyBots == null) emptyBots = new List<string>();
                            emptyBots.Add(kv.Key);
                        }
                    }
                }
                if (emptyBots != null)
                {
                    for (int i = 0; i < emptyBots.Count; i++)
                    {
                        string bid = emptyBots[i];
                        activePeerPingKeys.Remove(bid);
                        if (peerPingBots.Remove(bid)) statesChanged = true;
                        peerPingLabels.Remove(bid);
                    }
                }

                // Incoming waiting handoffs & outgoing handoffs
                for (int i = 0; i < dto.Handoffs.Count; i++)
                {
                    TeamHandoffItemDto h = dto.Handoffs[i];
                    if (h == null || string.IsNullOrEmpty(h.Id)) continue;
                    if (h.Dir == "in" && h.Status == "waiting")
                    {
                        string alertId = "team_handoff:" + h.Id;
                        if (surfacedAlertIds.Add(alertId))
                        {
                            string peer = string.IsNullOrEmpty(h.PeerName) ? I18n.T("同事", "Teammate") : h.PeerName;
                            string label = I18n.T("「", "“") + peer + I18n.T("」交来一件活", "” handed over a task");
                            if (!string.IsNullOrEmpty(targetBot))
                            {
                                AddPeerPingKeyLocked(targetBot, alertId, label);
                                statesChanged = true;
                            }
                            if (newAlerts == null) newAlerts = new List<PeerContactAlertDto>();
                            newAlerts.Add(new PeerContactAlertDto
                            {
                                AlertId = alertId,
                                Kind = "team_handoff",
                                BotId = targetBot,
                                PeerName = peer,
                                Title = label,
                                Summary = CompactOneLine(h.Text, 64),
                                Risk = h.Risk ?? "",
                                HandoffId = h.Id,
                                CreatedAt = h.CreatedAt ?? ""
                            });
                        }
                    }
                    else if (h.Dir == "out")
                    {
                        string outKey = "team_out:" + h.Id;
                        if (isBootstrap)
                        {
                            surfacedOutHandoffIds.Add(outKey);
                        }
                        else if ((h.Status == "waiting" || h.Status == "accepted" || h.Status == "running") &&
                                 surfacedOutHandoffIds.Add(outKey))
                        {
                            string peer = string.IsNullOrEmpty(h.PeerName) ? I18n.T("同事", "Teammate") : h.PeerName;
                            if (outgoingSummaries == null) outgoingSummaries = new List<string>();
                            outgoingSummaries.Add(I18n.T("交给「", "Handed over to “") + peer + I18n.T("」：", "” — ") + CompactOneLine(h.Text, 24));
                        }
                    }
                }

                // Join requests waiting for cabinet admission
                for (int i = 0; i < dto.JoinRequests.Count; i++)
                {
                    TeamJoinReqDto jr = dto.JoinRequests[i];
                    if (jr == null || string.IsNullOrEmpty(jr.Id)) continue;
                    string alertId = "team_admit:" + jr.Id;
                    if (surfacedAlertIds.Add(alertId))
                    {
                        string peer = string.IsNullOrEmpty(jr.Name) ? I18n.T("新同事", "New teammate") : jr.Name;
                        string label = I18n.T("「", "“") + peer + I18n.T("」申请入团", "” wants to join");
                        if (!string.IsNullOrEmpty(targetBot))
                        {
                            AddPeerPingKeyLocked(targetBot, alertId, label);
                            statesChanged = true;
                        }
                        if (newAlerts == null) newAlerts = new List<PeerContactAlertDto>();
                        newAlerts.Add(new PeerContactAlertDto
                        {
                            AlertId = alertId,
                            Kind = "team_admit",
                            BotId = targetBot,
                            PeerName = peer,
                            Title = label,
                            Summary = peer + I18n.T(" 想加入团体，等你点头放行", " wants to join. Approval needed."),
                            MemberId = jr.Id,
                            CreatedAt = jr.At ?? ""
                        });
                    }
                }

                // Unseen incoming team messages
                for (int i = 0; i < unseenMsgLogs.Count; i++)
                {
                    JsonValue lg = unseenMsgLogs[i];
                    string lid = lg.GetString("id");
                    string alertId = "team_message:" + lid;
                    if (surfacedAlertIds.Add(alertId))
                    {
                        string peer = lg.GetString("whoName", I18n.T("同事", "Teammate"));
                        string msgLine = lg.GetString("text");
                        if (string.IsNullOrEmpty(msgLine)) msgLine = lg.GetString("line", I18n.T("发来一条留言", " sent you a message"));
                        string label = I18n.T("「", "“") + peer + I18n.T("」发来留言", "” sent you a message");
                        if (!string.IsNullOrEmpty(targetBot))
                        {
                            AddPeerPingKeyLocked(targetBot, alertId, label);
                            statesChanged = true;
                        }
                        if (newAlerts == null) newAlerts = new List<PeerContactAlertDto>();
                        newAlerts.Add(new PeerContactAlertDto
                        {
                            AlertId = alertId,
                            Kind = "team_message",
                            BotId = targetBot,
                            PeerName = peer,
                            Title = label,
                            Summary = CompactOneLine(msgLine, 64),
                            CreatedAt = lg.GetString("at")
                        });
                    }
                }
            }

            if (statesChanged) ScheduleEmit(false, true);
            if (outgoingSummaries != null)
            {
                for (int i = 0; i < outgoingSummaries.Count; i++)
                    TriggerPeerSendPulse(pulseTargetBot, outgoingSummaries[i]);
            }
            if (newAlerts != null)
            {
                for (int i = 0; i < newAlerts.Count; i++)
                    SafeInvoke(PeerContactAlert, newAlerts[i]);
            }
        }

        static TeamStateDto ParseTeamState(JsonValue v)
        {
            TeamStateDto dto = new TeamStateDto();
            if (v == null || v.Kind != JsonKind.Object) return dto;
            dto.Kind = v.GetString("kind", "none");
            dto.TeamName = v.GetString("teamName");
            dto.MyName = v.GetString("myName");
            dto.PendingAdmit = v.GetBool("pendingAdmit", false);

            JsonValue inv = v.GetObject("invite");
            if (inv != null)
            {
                dto.InviteCode = inv.GetString("code");
                dto.InviteExpiresAt = inv.GetString("expiresAt");
            }

            List<JsonValue> roster = v.GetArray("roster");
            if (roster != null)
            {
                for (int i = 0; i < roster.Count; i++)
                {
                    JsonValue r = roster[i];
                    if (r == null || r.Kind != JsonKind.Object) continue;
                    string rid = r.GetString("id");
                    if (string.IsNullOrEmpty(rid)) continue;
                    dto.Roster.Add(new TeamRosterItemDto
                    {
                        Id = rid,
                        Name = r.GetString("name"),
                        Role = r.GetString("role"),
                        IsCabinet = r.GetBool("isCabinet", false),
                        Busy = r.GetBool("busy", false)
                    });
                }
            }

            int waitingIn = 0;
            List<JsonValue> handoffs = v.GetArray("handoffs");
            if (handoffs != null)
            {
                for (int i = 0; i < handoffs.Count; i++)
                {
                    JsonValue h = handoffs[i];
                    if (h == null || h.Kind != JsonKind.Object) continue;
                    string hid = h.GetString("id");
                    if (string.IsNullOrEmpty(hid)) continue;
                    TeamHandoffItemDto item = new TeamHandoffItemDto
                    {
                        Id = hid,
                        Dir = h.GetString("dir"),
                        PeerId = h.GetString("peerId"),
                        PeerName = h.GetString("peerName"),
                        Text = h.GetString("text"),
                        Status = h.GetString("status"),
                        Result = h.GetString("result"),
                        Reason = h.GetString("reason"),
                        Risk = h.GetString("risk"),
                        CreatedAt = h.GetString("createdAt")
                    };
                    if (item.Dir == "in" && item.Status == "waiting") waitingIn++;
                    dto.Handoffs.Add(item);
                }
            }

            List<JsonValue> joinReqs = v.GetArray("joinRequests");
            if (joinReqs != null)
            {
                for (int i = 0; i < joinReqs.Count; i++)
                {
                    JsonValue jr = joinReqs[i];
                    if (jr == null || jr.Kind != JsonKind.Object) continue;
                    string jid = jr.GetString("id");
                    if (string.IsNullOrEmpty(jid)) continue;
                    dto.JoinRequests.Add(new TeamJoinReqDto
                    {
                        Id = jid,
                        Name = jr.GetString("name"),
                        At = jr.GetString("at")
                    });
                }
            }

            JsonValue drawer = v.GetObject("drawer");
            int drPending = drawer != null ? drawer.GetInt("pending", 0) : 0;
            dto.PendingCount = Math.Max(drPending, waitingIn) + dto.JoinRequests.Count;
            return dto;
        }

        static BoardSummaryDto ParseBoardSummary(JsonValue v)
        {
            if (v == null || v.Kind != JsonKind.Object) return null;
            return new BoardSummaryDto
            {
                Id = v.GetString("id"),
                Name = v.GetString("name"),
                Role = v.GetString("role"),
                HostName = v.GetString("hostName"),
                Members = v.GetInt("members", 0),
                Unread = v.GetInt("unread", 0),
                LastSeq = v.GetInt("lastSeq", 0),
                BotId = v.GetString("botId")
            };
        }

        BoardDetailDto ParseBoardDetail(JsonValue v)
        {
            if (v == null || v.Kind != JsonKind.Object) return null;
            BoardSummaryDto sum = ParseBoardSummary(v);
            if (sum == null) return null;

            BoardDetailDto dto = new BoardDetailDto { Summary = sum };
            if (!string.IsNullOrEmpty(sum.Id))
            {
                lock (stateLock)
                {
                    if (!string.IsNullOrEmpty(sum.BotId)) boardToBot[sum.Id] = sum.BotId;
                    string cachedInvite;
                    if (boardInviteLinks.TryGetValue(sum.Id, out cachedInvite)) dto.InviteLink = cachedInvite ?? "";
                }
            }

            JsonValue bud = v.GetObject("budget");
            if (bud != null)
            {
                dto.WakesToday = bud.GetInt("wakesToday", 0);
                dto.SpendMonthCny = bud.GetDouble("spendMonthCny", 0.0);
            }

            List<JsonValue> msgs = v.GetArray("messages");
            if (msgs != null)
            {
                for (int i = 0; i < msgs.Count; i++)
                {
                    BoardMessageDto m = ParseBoardMessage(msgs[i]);
                    if (m != null && !string.IsNullOrEmpty(m.Id)) dto.Messages.Add(m);
                }
            }
            return dto;
        }

        static BoardMessageDto ParseBoardMessage(JsonValue m)
        {
            if (m == null || m.Kind != JsonKind.Object) return null;
            JsonValue author = m.GetObject("author");
            return new BoardMessageDto
            {
                Id = m.GetString("id"),
                BoardId = m.GetString("boardId"),
                Seq = m.GetInt("seq", 0),
                At = FormatMessageTimestamp(m.GetString("at")),
                AuthorName = author != null ? author.GetString("name") : "",
                Kind = m.GetString("kind", "post"),
                Text = m.GetString("text"),
                Mentions = m.GetStringList("mentions")
            };
        }

        DelegationLeaseDto ParseDelegationLease(JsonValue v)
        {
            if (v == null || v.Kind != JsonKind.Object) return null;
            string id = v.GetString("id");
            if (string.IsNullOrEmpty(id)) return null;

            string role = v.GetString("role");
            string grantorFp = v.GetString("grantorFingerprint");
            JsonValue grantee = v.GetObject("grantee");
            string granteeFp = grantee != null ? grantee.GetString("fingerprint") : "";
            string granteeName = grantee != null ? grantee.GetString("displayName") : "";

            string peerFp = (role == "requester") ? grantorFp : granteeFp;
            if (string.IsNullOrEmpty(peerFp)) peerFp = !string.IsNullOrEmpty(granteeFp) ? granteeFp : grantorFp;
            string peerName = (role == "requester") ? "" : granteeName;
            if (string.IsNullOrEmpty(peerName) && !string.IsNullOrEmpty(peerFp))
            {
                lock (stateLock)
                {
                    string known;
                    if (delegationPeerNames.TryGetValue(peerFp, out known) && !string.IsNullOrEmpty(known))
                        peerName = known;
                }
            }
            if (string.IsNullOrEmpty(peerName)) peerName = ShortFingerprint(peerFp);

            JsonValue receipt = v.GetObject("receipt");
            string recSummary = "";
            string recStatus = "";
            if (receipt != null)
            {
                recSummary = receipt.GetString("summary");
                if (string.IsNullOrEmpty(recSummary)) recSummary = receipt.GetString("progress");
                if (string.IsNullOrEmpty(recSummary)) recSummary = receipt.GetString("error");
                recStatus = receipt.GetString("status");
            }

            return new DelegationLeaseDto
            {
                Id = id,
                Role = role,
                PeerName = peerName,
                PeerFingerprint = peerFp,
                Objective = v.GetString("objective"),
                Active = v.GetBool("active", false),
                ExecutionStatus = v.GetString("executionStatus"),
                MaxSpendYuan = v.GetDouble("maxSpendYuan", 0.0),
                ExpiresAt = v.GetString("expiresAt"),
                ReceiptSummary = recSummary,
                ReceiptStatus = recStatus,
                ReceiptDelivery = v.GetString("receiptDelivery")
            };
        }

        static string ShortFingerprint(string fp)
        {
            if (string.IsNullOrWhiteSpace(fp)) return I18n.T("跨机伙伴", "Remote contact");
            string s = fp.Trim();
            return s.Length > 16 ? (s.Substring(0, 16) + "…") : s;
        }

        internal static string BuildDelegationShareCard(DelegationIdentityDto dto)
        {
            if (dto == null) return "";
            JsonValue obj = JsonValue.Object()
                .Set("format", "capy.peer_card")
                .Set("version", 1)
                .Set("ownerId", dto.OwnerId ?? "")
                .Set("deviceId", dto.DeviceId ?? "")
                .Set("fingerprint", dto.Fingerprint ?? "")
                .Set("publicKey", dto.PublicKey ?? "");
            if (!string.IsNullOrEmpty(dto.EncryptionPublicKey))
                obj.Set("encryptionPublicKey", dto.EncryptionPublicKey);
            return obj.ToJson();
        }

        internal static bool TryParseDelegationShareCard(
            string rawText,
            out string fingerprint,
            out string ownerId,
            out string publicKey,
            out string encryptionPublicKey,
            out string displayName,
            out string note)
        {
            fingerprint = "";
            ownerId = "";
            publicKey = "";
            encryptionPublicKey = "";
            displayName = "";
            note = "";
            if (string.IsNullOrWhiteSpace(rawText)) return false;

            string trimmed = rawText.Trim();
            if (trimmed.StartsWith("```", StringComparison.Ordinal))
            {
                int firstNl = trimmed.IndexOf('\n');
                if (firstNl > 0) trimmed = trimmed.Substring(firstNl + 1).Trim();
                if (trimmed.EndsWith("```", StringComparison.Ordinal))
                    trimmed = trimmed.Substring(0, trimmed.Length - 3).Trim();
            }

            // 1. Try JSON object (compact or pretty-printed)
            int objStart = trimmed.IndexOf('{');
            int objEnd = trimmed.LastIndexOf('}');
            if (objStart >= 0 && objEnd > objStart)
            {
                string jsonPart = trimmed.Substring(objStart, objEnd - objStart + 1);
                JsonValue jv = JsonValue.Parse(jsonPart);
                if (jv != null && jv.Kind == JsonKind.Object)
                {
                    fingerprint = jv.GetString("fingerprint", jv.GetString("fp")).Trim();
                    ownerId = jv.GetString("ownerId", jv.GetString("owner")).Trim();
                    publicKey = NormalizePemString(jv.GetString("publicKey", jv.GetString("pubKey")));
                    encryptionPublicKey = NormalizePemString(jv.GetString("encryptionPublicKey", jv.GetString("encPublicKey")));
                    displayName = jv.GetString("displayName", jv.GetString("name")).Trim();
                    note = jv.GetString("note").Trim();
                }
            }

            // 2. Fallback: key=value / key: value lines (supports multi-line PEM blocks or escaped \n)
            if (string.IsNullOrEmpty(fingerprint) || string.IsNullOrEmpty(publicKey))
            {
                string[] lines = trimmed.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');
                string activePemKey = "";
                StringBuilder pemBuf = null;

                for (int i = 0; i < lines.Length; i++)
                {
                    string ln = lines[i] ?? "";
                    string t = ln.Trim();
                    if (pemBuf != null)
                    {
                        if (t.Length > 0) pemBuf.Append('\n').Append(t);
                        if (t.IndexOf("-----END ", StringComparison.Ordinal) >= 0)
                        {
                            string pemVal = NormalizePemString(pemBuf.ToString());
                            if (activePemKey == "enc") encryptionPublicKey = pemVal;
                            else publicKey = pemVal;
                            pemBuf = null;
                            activePemKey = "";
                        }
                        continue;
                    }
                    if (t.Length == 0 || t.StartsWith("#", StringComparison.Ordinal)) continue;

                    int sep = t.IndexOf('=');
                    int colon = t.IndexOf(':');
                    if (sep < 0 || (colon > 0 && colon < sep)) sep = colon;
                    if (sep <= 0) continue;

                    string key = t.Substring(0, sep).Trim().ToLowerInvariant();
                    string val = t.Substring(sep + 1).Trim().Trim('"');
                    if (key == "fingerprint" || key == "fp") fingerprint = val;
                    else if (key == "ownerid" || key == "owner") ownerId = val;
                    else if (key == "displayname" || key == "name") displayName = val;
                    else if (key == "note") note = val;
                    else if (key == "publickey" || key == "pubkey" || key == "pub")
                    {
                        string norm = NormalizePemString(val);
                        if (norm.IndexOf("-----END ", StringComparison.Ordinal) >= 0) publicKey = norm;
                        else
                        {
                            activePemKey = "pub";
                            pemBuf = new StringBuilder(norm);
                        }
                    }
                    else if (key == "encryptionpublickey" || key == "encpublickey" || key == "enckey")
                    {
                        string norm = NormalizePemString(val);
                        if (norm.IndexOf("-----END ", StringComparison.Ordinal) >= 0) encryptionPublicKey = norm;
                        else
                        {
                            activePemKey = "enc";
                            pemBuf = new StringBuilder(norm);
                        }
                    }
                }
            }

            if (string.IsNullOrEmpty(fingerprint) || string.IsNullOrEmpty(publicKey)) return false;
            if (publicKey.IndexOf("BEGIN PUBLIC KEY", StringComparison.Ordinal) < 0) return false;
            if (string.IsNullOrEmpty(ownerId)) ownerId = fingerprint;
            return true;
        }

        static string NormalizePemString(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            return raw.Replace("\\r\\n", "\n").Replace("\\n", "\n").Replace("\r\n", "\n").Replace('\r', '\n').Trim();
        }

        static WorkTraceDto ParseWorkTrace(JsonValue v)
        {
            if (v == null || v.Kind != JsonKind.Object) return null;
            WorkTraceDto dto = new WorkTraceDto
            {
                WorkRootId = v.GetString("workRootId"),
                Objective = v.GetString("objective"),
                OwnerName = v.GetString("ownerName"),
                Status = v.GetString("status"),
                StatusText = v.GetString("statusText")
            };

            List<JsonValue> nodes = v.GetArray("nodes");
            if (nodes != null)
            {
                for (int i = 0; i < nodes.Count; i++)
                {
                    JsonValue n = nodes[i];
                    if (n == null || n.Kind != JsonKind.Object) continue;
                    dto.Nodes.Add(new WorkTraceNodeDto
                    {
                        TaskId = n.GetString("taskId"),
                        ParentTaskId = n.GetString("parentTaskId"),
                        Depth = n.GetInt("depth", 0),
                        BotId = n.GetString("botId"),
                        BotName = n.GetString("botName"),
                        Objective = n.GetString("objective"),
                        Status = n.GetString("status"),
                        StatusText = n.GetString("statusText"),
                        Note = n.GetString("note")
                    });
                }
            }

            List<JsonValue> handoffs = v.GetArray("handoffs");
            if (handoffs != null)
            {
                for (int i = 0; i < handoffs.Count; i++)
                {
                    JsonValue h = handoffs[i];
                    if (h == null || h.Kind != JsonKind.Object) continue;
                    dto.Handoffs.Add(new WorkTraceHandoffDto
                    {
                        Id = h.GetString("id"),
                        FromBotId = h.GetString("fromBotId"),
                        FromName = h.GetString("fromName"),
                        ToBotId = h.GetString("toBotId"),
                        ToName = h.GetString("toName"),
                        Summary = h.GetString("summary"),
                        Status = h.GetString("status"),
                        Reason = h.GetString("reason"),
                        CreatedAt = h.GetString("createdAt")
                    });
                }
            }
            return dto;
        }

        static string FormatWorkBudgetText(JsonValue bud)
        {
            if (bud == null || bud.Kind != JsonKind.Object) return "";
            JsonValue used = bud.GetObject("used");
            JsonValue policy = bud.GetObject("policy");
            double usedCny = used != null ? used.GetDouble("costCny", 0.0) : 0.0;
            int usedSteps = used != null ? used.GetInt("steps", 0) : 0;
            if (policy != null)
            {
                double maxCny = policy.GetDouble("maxCostCny", 0.0);
                int maxSteps = policy.GetInt("maxSteps", 0);
                if (maxCny > 0 || maxSteps > 0)
                    return string.Format(CultureInfo.InvariantCulture, I18n.T("已用 ¥{0:0.00} / ¥{1:0.00} · {2}/{3} 步", "¥{0:0.00} / ¥{1:0.00} spent · {2}/{3} steps"), usedCny, maxCny, usedSteps, maxSteps);
            }
            return string.Format(CultureInfo.InvariantCulture, I18n.T("已用 ¥{0:0.00} · {1} 步", usedSteps == 1 ? "¥{0:0.00} spent · {1} step" : "¥{0:0.00} spent · {1} steps"), usedCny, usedSteps);
        }

        static GoalItemDto ParseGoalItem(JsonValue g)
        {
            if (g == null || g.Kind != JsonKind.Object) return null;
            JsonValue spent = g.GetObject("spent");
            JsonValue budget = g.GetObject("budget");
            return new GoalItemDto
            {
                Id = g.GetString("id"),
                Code = g.GetString("code"),
                Title = g.GetString("title"),
                OwnerBotId = g.GetString("ownerBotId"),
                Status = g.GetString("status"),
                StatusText = g.GetString("statusText"),
                ScheduleText = g.GetString("scheduleText"),
                SpentYuan = spent != null ? spent.GetDouble("costCny", 0.0) : 0.0,
                BudgetYuan = budget != null ? budget.GetDouble("costCny", 0.0) : 0.0,
                Runs = g.GetInt("runs", 0)
            };
        }

        static RoutineItemDto ParseRoutineItem(JsonValue r)
        {
            if (r == null || r.Kind != JsonKind.Object) return null;
            int everyMin = r.GetInt("everyMinutes", 0);
            string watchFolder = r.GetString("watchFolder");
            string at = r.GetString("at");
            List<JsonValue> wdArr = r.GetArray("weekdays");

            string scheduleText;
            if (!string.IsNullOrEmpty(watchFolder))
            {
                scheduleText = everyMin > 0
                    ? (I18n.T("监控 ", "Watch ") + watchFolder + I18n.T(" · 每 ", " · every ") + everyMin + I18n.T(" 分钟", " min"))
                    : (I18n.T("监控 ", "Watch ") + watchFolder);
            }
            else if (everyMin > 0)
            {
                scheduleText = I18n.T("每 ", "Every ") + everyMin + I18n.T(" 分钟", " min");
            }
            else
            {
                string dayPart = FormatWeekdaysText(wdArr);
                scheduleText = string.IsNullOrEmpty(at) ? dayPart : (dayPart + " " + at);
            }

            RoutineItemDto plan = new RoutineItemDto
            {
                Id = r.GetString("id"),
                SkippedEmpty = r.GetBool("capySkipped", false),
                BotId = r.GetString("botId"),
                Title = r.GetString("title", I18n.T("例行任务", "Scheduled task")),
                ScheduleText = scheduleText,
                At = at,
                DayMask = RoutineSchedule.ReadDays(wdArr),
                ConversationId = r.GetString("conversationId"),
                LastRunAt = r.GetString("lastRunAt"),
                Advanced = everyMin > 0 || !string.IsNullOrEmpty(watchFolder) ||
                    !string.IsNullOrEmpty(r.GetString("eventTool")) || r.GetBool("asTask", false) ||
                    !string.IsNullOrEmpty(r.GetString("taskId")),
                Prompt = r.GetString("prompt"),
                Enabled = r.GetBool("enabled", true)
            };
            plan.Sources = ReportInput.Open(plan, r.GetString("capyDaily"));
            return plan;
        }

        static string FormatWeekdaysText(List<JsonValue> wdArr)
        {
            if (wdArr == null || wdArr.Count == 0 || wdArr.Count >= 7) return I18n.T("每天", "Daily");
            List<int> days = new List<int>(wdArr.Count);
            for (int i = 0; i < wdArr.Count; i++)
            {
                if (wdArr[i] != null && wdArr[i].Kind == JsonKind.Number)
                {
                    int d = (int)Math.Round(wdArr[i].NumVal);
                    if (d >= 0 && d <= 6 && !days.Contains(d)) days.Add(d);
                }
            }
            if (days.Count == 0 || days.Count >= 7) return I18n.T("每天", "Daily");
            if (days.Count == 5 && days.Contains(1) && days.Contains(2) && days.Contains(3) && days.Contains(4) && days.Contains(5))
                return I18n.T("工作日", "Weekdays");
            string[] names = { I18n.T("周日", "Sun"), I18n.T("周一", "Mon"), I18n.T("周二", "Tue"), I18n.T("周三", "Wed"), I18n.T("周四", "Thu"), I18n.T("周五", "Fri"), I18n.T("周六", "Sat") };
            days.Sort();
            string[] parts = new string[days.Count];
            for (int i = 0; i < days.Count; i++) parts[i] = names[days[i]];
            return string.Join(I18n.T("、", ", "), parts);
        }

        static BrowserStatusDto ParseBrowserStatus(string botId, JsonValue v)
        {
            BrowserStatusDto dto = new BrowserStatusDto { BotId = botId ?? "" };
            if (v == null || v.Kind != JsonKind.Object) return dto;
            dto.Enabled = v.GetBool("enabled", false);
            dto.AllowedHosts = v.GetStringList("allowedHosts");

            JsonValue pendingSite = v.GetObject("pendingSite");
            if (pendingSite != null) dto.PendingSiteHost = pendingSite.GetString("host");

            JsonValue paused = v.GetObject("paused");
            if (paused != null) dto.PausedReason = paused.GetString("reason");

            List<JsonValue> sessions = v.GetArray("sessions");
            if (sessions != null && sessions.Count > 0)
            {
                JsonValue chosen = null;
                for (int i = 0; i < sessions.Count; i++)
                {
                    JsonValue s = sessions[i];
                    if (s == null || s.Kind != JsonKind.Object) continue;
                    if (chosen == null && string.IsNullOrEmpty(botId)) chosen = s;
                    if (!string.IsNullOrEmpty(botId) && string.Equals(s.GetString("botId"), botId, StringComparison.Ordinal))
                    {
                        chosen = s;
                        break;
                    }
                }
                if (chosen != null)
                {
                    dto.ActiveUrl = chosen.GetString("url");
                    dto.ActiveTitle = chosen.GetString("title");
                    string sst = chosen.GetString("state");
                    dto.SessionId = chosen.GetString("sessionId");
                    dto.ManualTakeover = sst == "manual_takeover";
                    dto.NeedsTakeover = sst == "login_required" || dto.ManualTakeover;
                }
            }
            return dto;
        }

        void MaybeEmitBrowserGate(BrowserStatusDto dto)
        {
            if (disposed || dto == null) return;
            bool shouldEmit = false;
            lock (stateLock)
            {
                if (!string.IsNullOrEmpty(dto.PendingSiteHost))
                {
                    // 允许站点列表在整个引擎中共享，登录状态属于各自的浏览器。
                    shouldEmit = surfacedBrowserGates.Add("site:" + dto.PendingSiteHost);
                }
                else
                {
                    string key = "takeover:" + dto.BotId + ":";
                    string phase = key + dto.SessionId + (dto.ManualTakeover ? ":manual" : ":login");
                    surfacedBrowserGates.RemoveWhere(delegate(string old) {
                        return old.StartsWith("site:", StringComparison.Ordinal) ||
                            (old.StartsWith(key, StringComparison.Ordinal) && (!dto.NeedsTakeover || old != phase));
                    });
                    if (dto.NeedsTakeover) shouldEmit = surfacedBrowserGates.Add(phase);
                }
            }
            if (shouldEmit) SafeInvoke(BrowserGateRequested, dto);
        }

        void ProbeBrowserGateDebounced(string botId)
        {
            if (disposed || !ready) return;
            long nowTicks = DateTime.UtcNow.Ticks;
            lock (stateLock)
            {
                if (nowTicks - lastBrowserProbeTicks < TimeSpan.TicksPerSecond * 2) return;
                lastBrowserProbeTicks = nowTicks;
            }
            string targetBot = botId;
            ThreadPool.QueueUserWorkItem(delegate
            {
                if (disposed || !ready) return;
                try
                {
                    string bid = !string.IsNullOrWhiteSpace(targetBot) ? targetBot.Trim() : activeBotId;
                    JsonValue data = InvokeSync("browser.status", JsonValue.Object().Set("botId", bid ?? ""), 8000);
                    BrowserStatusDto dto = ParseBrowserStatus(bid, data);
                    MaybeEmitBrowserGate(dto);
                }
                catch { }
            });
        }

        static string DeriveEmotionFromMessage(AssistantMessageView mv)
        {
            switch (mv.Status)
            {
                case "awaiting_approval": return "waiting";
                case "queued":
                case "thinking": return "thinking";
                case "tool_running":
                    string n = (mv.ActiveToolName ?? "").ToLowerInvariant();
                    return (n.Contains("search") || n.Contains("browser") || n.Contains("http") || n.Contains("web") || n.Contains("knowledge"))
                        ? "searching" : "working";
                case "streaming": return "writing";
                case "error": return "error";
                case "done": return mv.HasWarning ? "notice" : "done";
                default: return "idle";
            }
        }

        static string DeriveStatusTextFromMessage(AssistantMessageView mv)
        {
            switch (mv.Status)
            {
                case "awaiting_approval": return I18n.T("等待你确认操作...", "Waiting for approval…");
                case "tool_running": return string.IsNullOrEmpty(mv.ActiveToolTitle) ? I18n.T("正在动手处理...", "Working…") : (I18n.T("正在动手：", "Running ") + mv.ActiveToolTitle);
                case "thinking":
                case "queued": return I18n.T("正在思考与安排...", "Thinking…");
                case "streaming": return I18n.T("正在整理回复...", "Writing a reply…");
                case "error": return string.IsNullOrEmpty(mv.ErrorText) ? I18n.T("遇到一点问题", "Something went wrong") : mv.ErrorText;
                case "done": return mv.HasWarning ? I18n.T("回复附有提示，请核对", "Check the note in the reply") : I18n.T("已完成", "Done");
                default: return "";
            }
        }

        static string DeriveBubbleFromMessage(string emo)
        {
            if (emo == "waiting") return I18n.T("❓ 等你点一下!", "❓ Your call!");
            if (emo == "searching") return I18n.T("🔍 正在查资料...", "🔍 Looking it up…");
            if (emo == "working") return I18n.T("🛠️ 正在动手干活...", "🛠 Working…");
            if (emo == "error") return I18n.T("😥 遇到点小问题", "😥 I’m stuck");
            return "";
        }

        // ── Guaranteed Clean Process Shutdown ─────────────────────────────────

        void KillEngineProcess()
        {
            Process p;
            IntPtr job;
            lock (lifecycleLock)
            {
                expectedExit = true;
                p = engineProc;
                engineProc = null;
                job = engineJobHandle;
                engineJobHandle = IntPtr.Zero;
            }
            try
            {
                if (p != null)
                {
                    try
                    {
                        if (!p.HasExited)
                        {
                            try { p.StandardInput.Close(); } catch { }
                            p.WaitForExit(1200);
                        }
                    }
                    catch { }
                }

                // Closing the Job Object immediately terminates node.exe (if still alive) AND every grandchild process.
                SafeCloseJobHandle(job);

                if (p != null)
                {
                    try
                    {
                        if (!p.HasExited)
                        {
                            if (job != IntPtr.Zero) p.WaitForExit(1500);
                            if (!p.HasExited)
                            {
                                try { p.Kill(); } catch { }
                                try { p.WaitForExit(2000); } catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
            finally
            {
                if (p != null) { try { p.Dispose(); } catch { } }
            }
        }

        public void Dispose()
        {
            Thread st;
            lock (lifecycleLock)
            {
                if (disposed) return;
                disposed = true;
                ready = false;
                expectedExit = true;
                engineGeneration++;
                st = sseThread;
                sseThread = null;
            }

            DisposeHandbookWatcher();
            bool emitNotBusy = false;
            lock (stateLock)
            {
                peerPingBots.Clear();
                peerPingLabels.Clear();
                peerSendUntilUtc.Clear();
                activePeerPingKeys.Clear();
                activeTurnConvs.Clear();
                warningTurns.Clear();
                automaticTurns.Clear();
                submittingBots.Clear();
                startedTurns.Clear();
                activeTasks.Clear();
                activeWorks.Clear();
                activeDelegatedLeases.Clear();
                if (lastBusyRunState)
                {
                    lastBusyRunState = false;
                    emitNotBusy = true;
                }
            }
            if (emitNotBusy) SafeInvoke(BusyRunStateChanged, false);
            try { disposeEvent.Set(); } catch { }
            AbortActiveSse();
            try { emitTimer.Dispose(); } catch { }
            try { doneClearTimer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
            try { doneClearTimer.Dispose(); } catch { }
            lock (streamCoalesceLock) { streamCoalesceStates.Clear(); }
            try { streamCoalesceTimer.Change(Timeout.Infinite, Timeout.Infinite); } catch { }
            try { streamCoalesceTimer.Dispose(); } catch { }
            KillEngineProcess();

            if (st != null && st.IsAlive) { try { st.Join(300); } catch { } }
            try { disposeEvent.Dispose(); } catch { }
        }
    }
}
