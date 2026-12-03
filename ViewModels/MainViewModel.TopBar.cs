using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using TraeTools.Models;

namespace TraeTools.ViewModels;

/// <summary>
/// <see cref="MainViewModel"/> 的增量部分：顶栏的「当前账号 + 下拉切换」。
///
/// 上游原本只能在「账号切换」页里选账号再点切换；本文件把同一套能力提到顶栏，
/// 任何页面都能一眼看到当前账号并直接切走。
///
/// 数据来源有两层：
///   1. 已建档时，列表/选中项复用 <see cref="SwitchViewModel"/> 的账号集合（冷切换目标）；
///   2. 尚未建档时，回退显示 config.json 里的当前签到账号（标注「未建档」），
///      避免顶栏下拉一片空白、让人误以为账号丢了。
///
/// 切换执行仍走上游既有的 SwitchAccount 命令；未建档账号只会被引导到建档页，
/// 不会凭空发起冷切换。
/// </summary>
public partial class MainViewModel
{
    /// <summary>顶栏下拉的展示列表（由 <see cref="RebuildTopAccounts"/> 重建）。</summary>
    private readonly ObservableCollection<AccountInfo> _topAccounts = new();

    /// <summary>未建档时用于占位的当前签到账号（不在切换页集合里）。</summary>
    private AccountInfo? _topFallbackAccount;

    /// <summary>顶栏下拉的账号列表。</summary>
    public ObservableCollection<AccountInfo> TopAccounts => _topAccounts;

    /// <summary>
    /// 顶栏下拉当前选中的账号。有建档时与切换页选中项保持同一对象；
    /// 未建档时选中占位账号（仅展示，切换会提示先建档）。
    /// </summary>
    public AccountInfo? TopSelectedAccount
    {
        get => _switch.Accounts.Count > 0 ? _switch.SelectedAccount : _topFallbackAccount;
        set
        {
            // 下拉列表刷新时 ComboBox 会把选中项置空，这里忽略，
            // 否则会把切换页的选中状态一起清掉（表现为下拉又变空）。
            if (value == null) return;
            if (_switch.Accounts.Count == 0)
            {
                // 空列表下只有占位账号，无需真正切换选中项。
                if (ReferenceEquals(_topFallbackAccount, value)) return;
                _topFallbackAccount = value;
                OnPropertyChanged();
                return;
            }
            if (ReferenceEquals(_switch.SelectedAccount, value)) return;
            _switch.SelectedAccount = value;
            OnPropertyChanged();
        }
    }

    /// <summary>当前真正生效（激活）的账号文案，用于顶栏右侧提示；无账号时给出明确说明。</summary>
    public string TopActiveAccountText
    {
        get
        {
            var cfg = AppConfig;
            if (cfg == null || cfg.Accounts.Count == 0) return "尚未添加账号";
            var acc = cfg.Accounts.FirstOrDefault(a => a.Id == cfg.ActiveAccountId) ?? cfg.Accounts[0];
            var name = string.IsNullOrEmpty(acc.Name) ? $"账号@{acc.Id[..Math.Min(6, acc.Id.Length)]}" : acc.Name;
            var archived = !string.IsNullOrWhiteSpace(acc.Name)
                           && _switch.Accounts.Any(a => string.Equals(a.Name, acc.Name, StringComparison.OrdinalIgnoreCase));
            return archived ? $"当前生效：{name}" : $"当前生效：{name}（未建档）";
        }
    }

    /// <summary>切换是否进行中（顶栏按钮据此禁用，避免并发切换）。</summary>
    public bool TopIsSwitching => _switch.IsSwitching;

    /// <summary>
    /// 刷新顶栏展示。账号增删、激活账号变化、建档列表变化后调用（调用方负责在 UI 线程上调用）。
    /// </summary>
    public void RefreshTopBar()
    {
        try
        {
            RebuildTopAccounts();
        }
        catch { /* 顶栏刷新失败不影响功能 */ }
    }

    /// <summary>
    /// 重建顶栏列表：有建档用建档列表，无建档回退到当前签到账号。
    /// 同时确保选中项落在列表内（否则 ComboBox 会显示空白）。
    /// </summary>
    private void RebuildTopAccounts()
    {
        _topAccounts.Clear();
        _topFallbackAccount = null;

        if (_switch.Accounts.Count > 0)
        {
            foreach (var acc in _switch.Accounts)
                _topAccounts.Add(acc);

            if (_switch.SelectedAccount == null || !_topAccounts.Contains(_switch.SelectedAccount))
            {
                var cfg = AppConfig;
                var active = cfg?.Accounts.FirstOrDefault(a => a.Id == cfg.ActiveAccountId)
                             ?? cfg?.Accounts.FirstOrDefault();
                _switch.SelectedAccount = _topAccounts.FirstOrDefault(a => a.IsCurrent)
                    ?? (active != null
                        ? _topAccounts.FirstOrDefault(a => string.Equals(a.Name, active.Name, StringComparison.OrdinalIgnoreCase))
                        : null)
                    ?? _topAccounts.FirstOrDefault();
            }
        }
        else
        {
            var cfg = AppConfig;
            var active = cfg?.Accounts.FirstOrDefault(a => a.Id == cfg.ActiveAccountId)
                         ?? cfg?.Accounts.FirstOrDefault();
            if (active != null)
            {
                var displayName = string.IsNullOrWhiteSpace(active.Name)
                    ? $"账号@{active.Id[..Math.Min(6, active.Id.Length)]}"
                    : active.Name!;
                _topFallbackAccount = new AccountInfo
                {
                    Id = active.Id,
                    Name = displayName,
                    Initial = displayName.Length > 0 ? displayName[..1] : "?",
                    Status = "未建档",
                    StatusType = "warn",
                    IsCurrent = true,
                };
                _topAccounts.Add(_topFallbackAccount);
            }
        }

        OnPropertyChanged(nameof(TopAccounts));
        OnPropertyChanged(nameof(TopSelectedAccount));
        OnPropertyChanged(nameof(TopActiveAccountText));
        OnPropertyChanged(nameof(TopIsSwitching));
    }

    /// <summary>
    /// 顶栏「切换」：先跳到账号切换页（切换过程的 5 步进度与日志在那里可见），
    /// 再执行上游既有的冷切换命令。未建档账号只引导建档，不发起切换。
    /// </summary>
    [RelayCommand]
    private async Task SwitchToSelectedAccountAsync()
    {
        try
        {
            var selected = TopSelectedAccount;
            if (selected == null)
            {
                Navigate("switch");
                return;
            }

            var target = _switch.Accounts.FirstOrDefault(a =>
                             !string.IsNullOrEmpty(a.Id)
                             && string.Equals(a.Id, selected.Id, StringComparison.OrdinalIgnoreCase))
                         ?? _switch.Accounts.FirstOrDefault(a =>
                             string.Equals(a.Name, selected.Name, StringComparison.OrdinalIgnoreCase));

            if (target == null)
            {
                _switch.LogText += $"\n[{DateTime.Now:HH:mm:ss}] 账号「{selected.Name}」尚未建档：请先在客户端登录该账号后点「建档」，再进行冷切换";
                Navigate("switch");
                return;
            }

            _switch.SelectedAccount = target;
            Navigate("switch");
            OnPropertyChanged(nameof(TopIsSwitching));
            await _switch.SwitchAccountCommand.ExecuteAsync(null);
        }
        catch { /* 失败原因由切换页日志呈现 */ }
        finally
        {
            RefreshTopBar();
        }
    }
}
