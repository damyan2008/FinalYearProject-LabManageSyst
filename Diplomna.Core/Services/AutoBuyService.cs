using System.Globalization;
using Diplomna.Core.Common;
using Diplomna.Core.DTOs.AutoBuy;
using Diplomna.Core.DTOs.Items;
using Diplomna.Data;
using Diplomna.Data.Models;
using Diplomna.Data.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace Diplomna.Core.Services
{
    public class AutoBuyService : IAutoBuyService
    {
        private const string SettingNotFound = "This autobuy setting no longer exists.";
        private const string RequestNotFound = "This request is no longer available.";
        private const int MaxCalendarDays = 62;
        private const int NamesInDisplayName = 3;

        private readonly ApplicationDbContext dbContext;

        public AutoBuyService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        // ---------------------------------------------------------------- reading

        public async Task<ServiceResult<List<AutoBuySettingDto>>> GetAsync(int labId, string userId)
        {
            var role = await this.dbContext.GetLabRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult<List<AutoBuySettingDto>>.NotFound(LabQueries.LabNotFound);
            }

            var settings = await this.LoadSettingsAsync(a => a.LabId == labId, userId, role.Value);
            return ServiceResult<List<AutoBuySettingDto>>.Success(settings);
        }

        public async Task<ServiceResult<List<AutoBuyRunDto>>> GetCalendarAsync(
            int labId, string userId, DateTime fromUtc, DateTime toUtc)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<List<AutoBuyRunDto>>.NotFound(LabQueries.LabNotFound);
            }

            fromUtc = DateTime.SpecifyKind(fromUtc.ToUniversalTime(), DateTimeKind.Utc);
            toUtc = DateTime.SpecifyKind(toUtc.ToUniversalTime(), DateTimeKind.Utc);

            if (toUtc <= fromUtc || (toUtc - fromUtc).TotalDays > MaxCalendarDays)
            {
                return ServiceResult<List<AutoBuyRunDto>>.Invalid($"Ask for at most {MaxCalendarDays} days at a time.");
            }

            var settings = await this.VisibleSettings()
                .AsNoTracking()
                .Where(a => a.LabId == labId)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    a.SectorId,
                    SectorName = a.Sector.Name,
                    a.Frequency,
                    a.DayOfWeek,
                    a.DayOfMonth,
                    a.TimeOfDay,
                    a.TimeZoneId,
                    a.Status,
                    a.ActivatedOn,
                    ItemNames = a.Items.OrderBy(si => si.Item.Name).Select(si => si.Item.Name).ToList()
                })
                .ToListAsync();

            var now = DateTime.UtcNow;
            var runs = new List<AutoBuyRunDto>();

            foreach (var setting in settings)
            {
                // Active: from when it started. Pending: it can only start running once it is approved.
                var startsOn = setting.Status == AutoBuySettingStatus.Active ? setting.ActivatedOn ?? now : now;
                var from = startsOn > fromUtc ? startsOn : fromUtc;

                if (from >= toUtc)
                {
                    continue;
                }

                var displayName = DisplayName(setting.Name, setting.ItemNames);
                var scheduleText = AutoBuySchedule.Describe(
                    setting.Frequency, setting.DayOfWeek, setting.DayOfMonth, setting.TimeOfDay);

                var times = AutoBuySchedule.RunsBetween(
                    setting.Frequency, setting.DayOfWeek, setting.DayOfMonth, setting.TimeOfDay, setting.TimeZoneId,
                    from, toUtc);

                runs.AddRange(times.Select(time => new AutoBuyRunDto
                {
                    SettingId = setting.Id,
                    DisplayName = displayName,
                    SectorId = setting.SectorId,
                    SectorName = setting.SectorName,
                    ScheduleText = scheduleText,
                    Status = setting.Status,
                    RunsOn = time,
                    ItemNames = setting.ItemNames
                }));
            }

            return ServiceResult<List<AutoBuyRunDto>>.Success(runs.OrderBy(r => r.RunsOn).ToList());
        }

        public async Task<ServiceResult<List<AutoBuyItemOptionDto>>> GetItemOptionsAsync(int labId, int sectorId, string userId)
        {
            if (await this.dbContext.GetLabRoleAsync(labId, userId) == null)
            {
                return ServiceResult<List<AutoBuyItemOptionDto>>.NotFound(LabQueries.LabNotFound);
            }

            if (!await this.dbContext.Sectors.AnyAsync(s => s.Id == sectorId && s.LabId == labId && !s.IsDeleted))
            {
                return ServiceResult<List<AutoBuyItemOptionDto>>.NotFound("Sector not found.");
            }

            var items = await this.dbContext.Items
                .AsNoTracking()
                .Where(i => i.SectorId == sectorId)
                .OrderBy(i => i.Name)
                .Select(i => new
                {
                    i.Id,
                    i.Name,
                    i.ImageUrl,
                    i.Price,
                    Units = i.Units
                        .OrderBy(u => u.CreatedOn)
                        .ThenBy(u => u.Id)
                        .Select(u => new { u.Id, u.Condition, u.CreatedOn })
                        .ToList()
                })
                .ToListAsync();

            var options = items
                .Select(i => new AutoBuyItemOptionDto
                {
                    Id = i.Id,
                    Name = i.Name,
                    ImageUrl = i.ImageUrl,
                    Price = i.Price,
                    // Numbered the same way as in the item dialog.
                    Units = i.Units
                        .Select((u, index) => new ItemUnitDto
                        {
                            Id = u.Id,
                            Number = index + 1,
                            Condition = u.Condition,
                            CreatedOn = u.CreatedOn
                        })
                        .ToList()
                })
                .ToList();

            return ServiceResult<List<AutoBuyItemOptionDto>>.Success(options);
        }

        // ---------------------------------------------------------------- adding

        public async Task<ServiceResult<AutoBuySettingDto>> CreateAsync(int labId, string userId, CreateAutoBuyDto dto)
        {
            var role = await this.dbContext.GetLabRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult<AutoBuySettingDto>.NotFound(LabQueries.LabNotFound);
            }

            var sector = await this.dbContext.Sectors
                .AsNoTracking()
                .FirstOrDefaultAsync(s => s.Id == dto.SectorId && s.LabId == labId && !s.IsDeleted);

            if (sector == null)
            {
                return ServiceResult<AutoBuySettingDto>.Invalid("Choose a sector.", nameof(CreateAutoBuyDto.SectorId));
            }

            var frequency = dto.Frequency!.Value;

            if (frequency == AutoBuyFrequency.Weekly && dto.DayOfWeek == null)
            {
                return ServiceResult<AutoBuySettingDto>.Invalid("Choose a day of the week.", nameof(CreateAutoBuyDto.DayOfWeek));
            }

            if (frequency == AutoBuyFrequency.Monthly && dto.DayOfMonth == null)
            {
                return ServiceResult<AutoBuySettingDto>.Invalid("Choose a day of the month.", nameof(CreateAutoBuyDto.DayOfMonth));
            }

            if (!TimeOnly.TryParseExact(dto.Time, "HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var time))
            {
                return ServiceResult<AutoBuySettingDto>.Invalid("Use a time like 09:00.", nameof(CreateAutoBuyDto.Time));
            }

            if (!AutoBuySchedule.TryFindTimeZone(dto.TimeZone, out _))
            {
                return ServiceResult<AutoBuySettingDto>.Invalid(
                    "Your browser's time zone is not known to the server.", nameof(CreateAutoBuyDto.TimeZone));
            }

            var itemIds = dto.Items.Select(i => i.ItemId).ToList();

            if (itemIds.Distinct().Count() != itemIds.Count)
            {
                return ServiceResult<AutoBuySettingDto>.Invalid("An item was selected twice.", nameof(CreateAutoBuyDto.Items));
            }

            var items = await this.dbContext.Items
                .AsNoTracking()
                .Where(i => itemIds.Contains(i.Id) && i.SectorId == sector.Id)
                .Select(i => new { i.Id, i.Name, UnitIds = i.Units.Select(u => u.Id).ToList() })
                .ToDictionaryAsync(i => i.Id);

            if (items.Count != itemIds.Count)
            {
                return ServiceResult<AutoBuySettingDto>.Invalid(
                    "Some of the selected items are no longer in this sector. Refresh and try again.",
                    nameof(CreateAutoBuyDto.Items));
            }

            foreach (var selection in dto.Items)
            {
                var item = items[selection.ItemId];
                var excluded = selection.ExcludedUnitIds.Distinct().ToList();

                if (excluded.Any(id => !item.UnitIds.Contains(id)))
                {
                    return ServiceResult<AutoBuySettingDto>.Invalid(
                        $"Some pieces of \"{item.Name}\" were removed in the meantime. Refresh and try again.",
                        nameof(CreateAutoBuyDto.Items));
                }

                if (item.UnitIds.Count > 0 && excluded.Count == item.UnitIds.Count)
                {
                    return ServiceResult<AutoBuySettingDto>.Invalid(
                        $"Every piece of \"{item.Name}\" is unticked. Untick the whole item instead.",
                        nameof(CreateAutoBuyDto.Items));
                }
            }

            var canManage = LabPermissions.CanManageAutoBuy(role.Value);
            var now = DateTime.UtcNow;

            var setting = new AutoBuySetting
            {
                LabId = labId,
                SectorId = sector.Id,
                Name = ItemInventory.CleanOptional(dto.Name),
                Frequency = frequency,
                DayOfWeek = frequency == AutoBuyFrequency.Weekly ? dto.DayOfWeek : null,
                DayOfMonth = frequency == AutoBuyFrequency.Monthly ? dto.DayOfMonth : null,
                TimeOfDay = time,
                TimeZoneId = dto.TimeZone,
                CreatedById = userId,
                CreatedOn = now,
                Status = canManage ? AutoBuySettingStatus.Active : AutoBuySettingStatus.Pending
            };

            foreach (var selection in dto.Items)
            {
                var settingItem = new AutoBuySettingItem { ItemId = selection.ItemId };

                foreach (var unitId in selection.ExcludedUnitIds.Distinct())
                {
                    settingItem.ExcludedUnits.Add(new AutoBuyExcludedUnit { ItemUnitId = unitId });
                }

                setting.Items.Add(settingItem);
            }

            if (canManage)
            {
                Activate(setting, now);
            }

            this.dbContext.AutoBuySettings.Add(setting);

            if (!canManage)
            {
                var request = new AutoBuyRequest
                {
                    Type = AutoBuyRequestType.Add,
                    AutoBuySetting = setting,
                    RequestedById = userId,
                    CreatedOn = now
                };

                this.dbContext.AutoBuyRequests.Add(request);

                var itemNames = items.Values.Select(i => i.Name).OrderBy(n => n).ToList();
                await this.NotifyManagersOfRequestAsync(request, setting, sector.Name, itemNames);
            }

            await this.dbContext.SaveChangesAsync();

            var created = await this.LoadSettingsAsync(a => a.Id == setting.Id, userId, role.Value);
            return ServiceResult<AutoBuySettingDto>.Success(created.Single());
        }

        // ---------------------------------------------------------------- removing

        public async Task<ServiceResult<AutoBuyRemoveResultDto>> RemoveAsync(int labId, int settingId, string userId)
        {
            var role = await this.dbContext.GetLabRoleAsync(labId, userId);

            if (role == null)
            {
                return ServiceResult<AutoBuyRemoveResultDto>.NotFound(LabQueries.LabNotFound);
            }

            var setting = await this.VisibleSettings()
                .Include(a => a.Requests)
                .FirstOrDefaultAsync(a => a.Id == settingId && a.LabId == labId);

            if (setting == null)
            {
                return ServiceResult<AutoBuyRemoveResultDto>.NotFound(SettingNotFound);
            }

            var canManage = LabPermissions.CanManageAutoBuy(role.Value);
            var isMine = setting.CreatedById == userId;
            var pendingRequest = setting.Requests.FirstOrDefault(r => r.Status == AutoBuyRequestStatus.Pending);
            var now = DateTime.UtcNow;

            if (!canManage && !isMine)
            {
                return ServiceResult<AutoBuyRemoveResultDto>.Forbidden(
                    "Only the lab's owners and admins, or the person who made it, can remove this autobuy.");
            }

            if (setting.Status == AutoBuySettingStatus.Pending)
            {
                if (canManage && pendingRequest != null)
                {
                    // Removing a setting that waits for approval = rejecting the request.
                    var answer = await this.AnswerAsync(pendingRequest, setting, approve: false, userId, now);
                    return answer.Succeeded
                        ? ServiceResult<AutoBuyRemoveResultDto>.Success(new AutoBuyRemoveResultDto { Outcome = AutoBuyRemoveOutcome.Removed })
                        : ServiceResult<AutoBuyRemoveResultDto>.Invalid(answer.Error!);
                }

                // The member withdraws their own request.
                setting.Status = AutoBuySettingStatus.Cancelled;

                if (pendingRequest != null)
                {
                    pendingRequest.Status = AutoBuyRequestStatus.Cancelled;
                    pendingRequest.RespondedOn = now;
                    await this.CloseRequestNotificationsAsync(pendingRequest.Id);
                    await this.NotifyRequestClosedAsync(pendingRequest, setting, actorId: userId, closedText: "withdrew");
                }

                await this.dbContext.SaveChangesAsync();
                return ServiceResult<AutoBuyRemoveResultDto>.Success(
                    new AutoBuyRemoveResultDto { Outcome = AutoBuyRemoveOutcome.RequestWithdrawn });
            }

            if (canManage)
            {
                if (pendingRequest?.Type == AutoBuyRequestType.Remove)
                {
                    // Someone already asked for this: removing it answers their request.
                    var answer = await this.AnswerAsync(pendingRequest, setting, approve: true, userId, now);
                    return answer.Succeeded
                        ? ServiceResult<AutoBuyRemoveResultDto>.Success(new AutoBuyRemoveResultDto { Outcome = AutoBuyRemoveOutcome.Removed })
                        : ServiceResult<AutoBuyRemoveResultDto>.Invalid(answer.Error!);
                }

                MarkRemoved(setting, now);

                if (!isMine)
                {
                    await this.NotifyOwnerOfRemovalAsync(setting, userId);
                }

                await this.dbContext.SaveChangesAsync();
                return ServiceResult<AutoBuyRemoveResultDto>.Success(new AutoBuyRemoveResultDto { Outcome = AutoBuyRemoveOutcome.Removed });
            }

            // A member's own active setting: ask the owners and admins.
            if (pendingRequest != null)
            {
                return ServiceResult<AutoBuyRemoveResultDto>.Invalid(
                    "You already asked to remove this autobuy. Wait for an owner or admin to answer.");
            }

            var request = new AutoBuyRequest
            {
                Type = AutoBuyRequestType.Remove,
                AutoBuySetting = setting,
                RequestedById = userId,
                CreatedOn = now
            };

            this.dbContext.AutoBuyRequests.Add(request);

            var (sectorName, itemNames) = await this.GetSectorAndItemNamesAsync(setting.Id);
            await this.NotifyManagersOfRequestAsync(request, setting, sectorName, itemNames);

            await this.dbContext.SaveChangesAsync();

            return ServiceResult<AutoBuyRemoveResultDto>.Success(
                new AutoBuyRemoveResultDto { Outcome = AutoBuyRemoveOutcome.RemovalRequested });
        }

        // ---------------------------------------------------------------- answering requests

        public Task<ServiceResult> ApproveRequestAsync(int requestId, string userId)
            => this.ReviewAsync(requestId, userId, approve: true);

        public Task<ServiceResult> RejectRequestAsync(int requestId, string userId)
            => this.ReviewAsync(requestId, userId, approve: false);

        private async Task<ServiceResult> ReviewAsync(int requestId, string userId, bool approve)
        {
            var request = await this.dbContext.AutoBuyRequests
                .Include(r => r.AutoBuySetting)
                .FirstOrDefaultAsync(r => r.Id == requestId);

            if (request == null)
            {
                return ServiceResult.NotFound(RequestNotFound);
            }

            var role = await this.dbContext.GetLabRoleAsync(request.AutoBuySetting.LabId, userId);

            if (role == null)
            {
                return ServiceResult.NotFound(RequestNotFound);
            }

            if (!LabPermissions.CanManageAutoBuy(role.Value))
            {
                return ServiceResult.Forbidden("Only the lab's owners and admins can answer autobuy requests.");
            }

            if (request.Status != AutoBuyRequestStatus.Pending)
            {
                return ServiceResult.Invalid(request.Status == AutoBuyRequestStatus.Cancelled
                    ? "The request was withdrawn."
                    : "This request was already answered.");
            }

            return await this.AnswerAsync(request, request.AutoBuySetting, approve, userId, DateTime.UtcNow);
        }

        /// <summary>
        /// Approves or rejects a pending request, tells everyone who took part, and saves.
        /// </summary>
        private async Task<ServiceResult> AnswerAsync(
            AutoBuyRequest request, AutoBuySetting setting, bool approve, string reviewerId, DateTime now)
        {
            var sectorIsDeleted = await this.dbContext.Sectors
                .Where(s => s.Id == setting.SectorId)
                .Select(s => s.IsDeleted)
                .FirstAsync();

            if (sectorIsDeleted && approve)
            {
                return ServiceResult.Invalid("The sector was removed, so this autobuy can't be added.");
            }

            switch (request.Type, approve)
            {
                case (AutoBuyRequestType.Add, true):
                    setting.Status = AutoBuySettingStatus.Active;
                    Activate(setting, now);
                    break;

                case (AutoBuyRequestType.Add, false):
                    setting.Status = AutoBuySettingStatus.Rejected;
                    break;

                case (AutoBuyRequestType.Remove, true):
                    MarkRemoved(setting, now);
                    break;

                // A rejected removal leaves the setting running.
            }

            request.Status = approve ? AutoBuyRequestStatus.Approved : AutoBuyRequestStatus.Rejected;
            request.RespondedOn = now;
            request.ReviewedById = reviewerId;

            await this.CloseRequestNotificationsAsync(request.Id);
            await this.NotifyRequestClosedAsync(request, setting, reviewerId, approve ? "approved" : "rejected");

            await this.dbContext.SaveChangesAsync();
            return ServiceResult.Success();
        }

        // ---------------------------------------------------------------- running

        public Task<List<int>> GetDueSettingIdsAsync(DateTime utcNow, CancellationToken cancellationToken = default)
            => this.DueSettings(utcNow)
                .OrderBy(a => a.NextRunOn)
                .Select(a => a.Id)
                .ToListAsync(cancellationToken);

        public async Task RunAsync(int settingId, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            var setting = await this.DueSettings(utcNow)
                .Include(a => a.Items)
                    .ThenInclude(si => si.ExcludedUnits)
                .FirstOrDefaultAsync(a => a.Id == settingId, cancellationToken);

            if (setting == null)
            {
                // Removed, or already run by the time we got to it.
                return;
            }

            setting.LastRunOn = utcNow;
            setting.NextRunOn = NextRun(setting, utcNow);

            var itemIds = setting.Items.Select(si => si.ItemId).ToList();
            var items = await this.dbContext.Items
                .Include(i => i.Units)
                .Where(i => itemIds.Contains(i.Id))
                .ToDictionaryAsync(i => i.Id, cancellationToken);

            var purchase = new Purchase
            {
                LabId = setting.LabId,
                BoughtById = setting.CreatedById,
                BoughtOn = utcNow,
                AutoBuySettingId = setting.Id
            };

            foreach (var settingItem in setting.Items)
            {
                if (!items.TryGetValue(settingItem.ItemId, out var item))
                {
                    continue;
                }

                var excluded = settingItem.ExcludedUnits.Select(e => e.ItemUnitId).ToHashSet();

                // Only pieces that are not New get replaced.
                var worn = item.Units
                    .Where(u => u.Condition != ItemCondition.New && !excluded.Contains(u.Id))
                    .OrderBy(u => u.Id)
                    .ToList();

                if (worn.Count == 0)
                {
                    continue;
                }

                var line = new PurchaseLine
                {
                    ItemName = item.Name,
                    Quantity = worn.Count,
                    UnitPrice = item.Price,
                    CreatedItem = false,
                    Item = item
                };

                foreach (var old in worn)
                {
                    old.IsDeleted = true;
                    old.DeletedOn = utcNow;
                    old.ReplacedByPurchaseLine = line;

                    var replacement = new ItemUnit { Condition = ItemCondition.New, CreatedOn = utcNow, PurchaseLine = line };
                    item.Units.Add(replacement);
                    line.Units.Add(replacement);
                }

                purchase.Lines.Add(line);

                this.dbContext.ItemLogs.Add(new ItemLog
                {
                    Action = ItemLogAction.AutoReplaced,
                    QuantityChange = worn.Count,
                    ItemName = item.Name,
                    LabId = setting.LabId,
                    Item = item,
                    UserId = setting.CreatedById,
                    Date = utcNow
                });
            }

            // Nothing was worn: nothing is bought and nobody is notified, only the schedule moves on.
            if (purchase.Lines.Count > 0)
            {
                this.dbContext.Purchases.Add(purchase);
                await this.NotifyRunAsync(setting, purchase);
            }

            await this.dbContext.SaveChangesAsync(cancellationToken);
        }

        public async Task SkipRunAsync(int settingId, DateTime utcNow, CancellationToken cancellationToken = default)
        {
            var setting = await this.dbContext.AutoBuySettings.FirstOrDefaultAsync(a => a.Id == settingId, cancellationToken);

            if (setting?.Status != AutoBuySettingStatus.Active)
            {
                return;
            }

            setting.NextRunOn = NextRun(setting, utcNow);
            await this.dbContext.SaveChangesAsync(cancellationToken);
        }

        // ---------------------------------------------------------------- notifications

        /// <summary>
        /// "{member} asks to add / remove an autobuy ..." for every owner and admin, with Approve / Reject.
        /// </summary>
        private async Task NotifyManagersOfRequestAsync(
            AutoBuyRequest request, AutoBuySetting setting, string sectorName, List<string> itemNames)
        {
            var labName = await this.LabNameAsync(setting.LabId);
            var requesterName = await this.UserNameAsync(request.RequestedById);
            var schedule = Schedule(setting);
            var where = $"{labName} / {sectorName}";

            var message = request.Type == AutoBuyRequestType.Add
                ? $"{requesterName} asks to add an autobuy in {where}: {schedule}, for {string.Join(", ", itemNames)}."
                : $"{requesterName} asks to remove the autobuy \"{DisplayName(setting.Name, itemNames)}\" in {where} ({schedule}).";

            foreach (var managerId in await this.dbContext.GetLabManagerIdsAsync(setting.LabId))
            {
                this.dbContext.Notifications.Add(new Notification
                {
                    UserId = managerId,
                    Type = NotificationType.AutoBuyRequest,
                    LabId = setting.LabId,
                    Message = NotificationText.Fit(message),
                    AutoBuyRequest = request
                });
            }
        }

        /// <summary>
        /// After a request was approved, rejected or withdrawn: tells the member who asked
        /// and every owner/admin who got the request (except the person who just acted).
        /// </summary>
        private async Task NotifyRequestClosedAsync(AutoBuyRequest request, AutoBuySetting setting, string actorId, string closedText)
        {
            var (sectorName, itemNames) = await this.GetSectorAndItemNamesAsync(setting.Id);
            var labName = await this.LabNameAsync(setting.LabId);
            var actorName = await this.UserNameAsync(actorId);
            var requesterName = await this.UserNameAsync(request.RequestedById);

            var what = request.Type == AutoBuyRequestType.Add ? "add" : "remove";
            var details = $"request to {what} the autobuy \"{DisplayName(setting.Name, itemNames)}\" " +
                $"in {labName} / {sectorName} ({Schedule(setting)}).";

            // Request ids are only known after saving; a request created in this same call has no notifications yet.
            var askedIds = request.Id == 0
                ? new List<string>()
                : await this.dbContext.Notifications
                    .Where(n => n.AutoBuyRequestId == request.Id)
                    .Select(n => n.UserId)
                    .Distinct()
                    .ToListAsync();

            var recipients = askedIds
                .Append(request.RequestedById)
                .Where(id => id != actorId)
                .Distinct();

            foreach (var recipientId in recipients)
            {
                string message;

                if (actorId == request.RequestedById)
                {
                    // Only "withdrew" gets here: the member acted on their own request.
                    message = $"{actorName} {closedText} their {details}";
                }
                else
                {
                    var whose = recipientId == request.RequestedById ? "your" : $"{requesterName}'s";
                    message = $"{actorName} {closedText} {whose} {details}";
                }

                this.dbContext.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    Type = NotificationType.AutoBuyUpdate,
                    LabId = setting.LabId,
                    Message = NotificationText.Fit(message)
                });
            }
        }

        /// <summary>
        /// An owner or admin removed someone else's setting directly: tell the person who made it.
        /// </summary>
        private async Task NotifyOwnerOfRemovalAsync(AutoBuySetting setting, string removerId)
        {
            var (sectorName, itemNames) = await this.GetSectorAndItemNamesAsync(setting.Id);
            var labName = await this.LabNameAsync(setting.LabId);
            var removerName = await this.UserNameAsync(removerId);

            this.dbContext.Notifications.Add(new Notification
            {
                UserId = setting.CreatedById,
                Type = NotificationType.AutoBuyUpdate,
                LabId = setting.LabId,
                Message = NotificationText.Fit(
                    $"{removerName} removed your autobuy \"{DisplayName(setting.Name, itemNames)}\" " +
                    $"in {labName} / {sectorName} ({Schedule(setting)}).")
            });
        }

        /// <summary>
        /// "Your autobuy ... replaced ..." for the person who made it, "{user}'s autobuy ..." for every owner and admin.
        /// Linked to the purchase, so it can be reverted from the notification.
        /// </summary>
        private async Task NotifyRunAsync(AutoBuySetting setting, Purchase purchase)
        {
            var (sectorName, itemNames) = await this.GetSectorAndItemNamesAsync(setting.Id);
            var labName = await this.LabNameAsync(setting.LabId);
            var creatorName = await this.UserNameAsync(setting.CreatedById);

            var pieces = purchase.Lines.Sum(l => l.Quantity);
            var pieceWord = pieces == 1 ? "worn piece" : "worn pieces";
            var summary = NotificationText.Summary(purchase.Lines.Select(l => (l.ItemName, l.Quantity)));
            var details = $"autobuy \"{DisplayName(setting.Name, itemNames)}\" replaced {pieces} {pieceWord} " +
                $"with new ones in {labName} / {sectorName}: {summary}.";

            // The person who made it gets it only while they are still in the lab.
            var creatorIsMember = await this.dbContext.GetLabRoleAsync(setting.LabId, setting.CreatedById) != null;

            var recipients = (await this.dbContext.GetLabManagerIdsAsync(setting.LabId))
                .Concat(creatorIsMember ? new[] { setting.CreatedById } : Array.Empty<string>())
                .Distinct();

            foreach (var recipientId in recipients)
            {
                var message = recipientId == setting.CreatedById ? $"Your {details}" : $"{creatorName}'s {details}";

                this.dbContext.Notifications.Add(new Notification
                {
                    UserId = recipientId,
                    Type = NotificationType.Purchase,
                    LabId = setting.LabId,
                    Message = NotificationText.Fit(message),
                    Purchase = purchase
                });
            }
        }

        /// <summary>
        /// Answered requests no longer need attention.
        /// </summary>
        private async Task CloseRequestNotificationsAsync(int requestId)
        {
            var notifications = await this.dbContext.Notifications
                .Where(n => n.AutoBuyRequestId == requestId && !n.IsRead)
                .ToListAsync();

            foreach (var notification in notifications)
            {
                notification.IsRead = true;
            }
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>
        /// The name given to the setting, or "Beaker, Pipette, Flask +2".
        /// </summary>
        internal static string DisplayName(string? name, IReadOnlyCollection<string> itemNames)
        {
            if (!string.IsNullOrWhiteSpace(name))
            {
                return name;
            }

            if (itemNames.Count == 0)
            {
                return "Autobuy";
            }

            var shown = string.Join(", ", itemNames.Take(NamesInDisplayName));
            return itemNames.Count > NamesInDisplayName ? $"{shown} +{itemNames.Count - NamesInDisplayName}" : shown;
        }

        internal static string Schedule(AutoBuySetting setting)
            => AutoBuySchedule.Describe(setting.Frequency, setting.DayOfWeek, setting.DayOfMonth, setting.TimeOfDay);

        private static DateTime NextRun(AutoBuySetting setting, DateTime afterUtc)
            => AutoBuySchedule.NextRunUtc(
                setting.Frequency, setting.DayOfWeek, setting.DayOfMonth, setting.TimeOfDay, setting.TimeZoneId, afterUtc);

        private static void Activate(AutoBuySetting setting, DateTime now)
        {
            setting.ActivatedOn = now;
            setting.NextRunOn = NextRun(setting, now);
        }

        private static void MarkRemoved(AutoBuySetting setting, DateTime now)
        {
            setting.Status = AutoBuySettingStatus.Removed;
            setting.RemovedOn = now;
            setting.NextRunOn = null;
        }

        /// <summary>
        /// Settings people see: active or waiting for approval, in sectors and labs that still exist.
        /// </summary>
        private IQueryable<AutoBuySetting> VisibleSettings()
            => this.dbContext.AutoBuySettings
                .Where(a => (a.Status == AutoBuySettingStatus.Active || a.Status == AutoBuySettingStatus.Pending)
                    && !a.Sector.IsDeleted
                    && !a.Lab.IsDeleted);

        private IQueryable<AutoBuySetting> DueSettings(DateTime utcNow)
            => this.dbContext.AutoBuySettings
                .Where(a => a.Status == AutoBuySettingStatus.Active
                    && a.NextRunOn != null
                    && a.NextRunOn <= utcNow
                    && !a.Sector.IsDeleted
                    && !a.Lab.IsDeleted);

        private async Task<List<AutoBuySettingDto>> LoadSettingsAsync(
            System.Linq.Expressions.Expression<Func<AutoBuySetting, bool>> filter, string userId, LabRole role)
        {
            var rows = await this.VisibleSettings()
                .AsNoTracking()
                .Where(filter)
                .OrderBy(a => a.Sector.Name)
                .ThenBy(a => a.CreatedOn)
                .Select(a => new
                {
                    a.Id,
                    a.Name,
                    a.SectorId,
                    SectorName = a.Sector.Name,
                    a.Frequency,
                    a.DayOfWeek,
                    a.DayOfMonth,
                    a.TimeOfDay,
                    a.TimeZoneId,
                    a.Status,
                    a.NextRunOn,
                    a.LastRunOn,
                    a.CreatedById,
                    CreatedByUserName = a.CreatedBy.UserName!,
                    a.CreatedOn,
                    RemovalRequested = a.Requests.Any(r =>
                        r.Type == AutoBuyRequestType.Remove && r.Status == AutoBuyRequestStatus.Pending),
                    Items = a.Items
                        .OrderBy(si => si.Item.Name)
                        .Select(si => new AutoBuySettingItemDto
                        {
                            ItemId = si.ItemId,
                            Name = si.Item.Name,
                            ImageUrl = si.Item.ImageUrl,
                            TotalUnits = si.Item.Units.Count(),
                            ExcludedUnits = si.ExcludedUnits.Count(),
                            DueUnits = si.Item.Units.Count(u => u.Condition != ItemCondition.New
                                && !si.ExcludedUnits.Any(e => e.ItemUnitId == u.Id))
                        })
                        .ToList()
                })
                .ToListAsync();

            var canManage = LabPermissions.CanManageAutoBuy(role);

            return rows
                .Select(a =>
                {
                    var isMine = a.CreatedById == userId;

                    return new AutoBuySettingDto
                    {
                        Id = a.Id,
                        Name = a.Name,
                        DisplayName = DisplayName(a.Name, a.Items.Select(i => i.Name).ToList()),
                        SectorId = a.SectorId,
                        SectorName = a.SectorName,
                        Frequency = a.Frequency,
                        DayOfWeek = a.DayOfWeek,
                        DayOfMonth = a.DayOfMonth,
                        Time = a.TimeOfDay.ToString("HH:mm", CultureInfo.InvariantCulture),
                        TimeZone = a.TimeZoneId,
                        ScheduleText = AutoBuySchedule.Describe(a.Frequency, a.DayOfWeek, a.DayOfMonth, a.TimeOfDay),
                        Status = a.Status,
                        NextRunOn = a.NextRunOn,
                        LastRunOn = a.LastRunOn,
                        CreatedByUserName = a.CreatedByUserName,
                        CreatedOn = a.CreatedOn,
                        IsMine = isMine,
                        CanRemove = canManage || isMine,
                        // A member removing their own active setting only sends a request.
                        RemoveNeedsApproval = !canManage && a.Status == AutoBuySettingStatus.Active,
                        RemovalRequested = a.RemovalRequested,
                        Items = a.Items
                    };
                })
                .ToList();
        }

        private async Task<(string SectorName, List<string> ItemNames)> GetSectorAndItemNamesAsync(int settingId)
        {
            var info = await this.dbContext.AutoBuySettings
                .Where(a => a.Id == settingId)
                .Select(a => new
                {
                    SectorName = a.Sector.Name,
                    ItemNames = a.Items.OrderBy(si => si.Item.Name).Select(si => si.Item.Name).ToList()
                })
                .FirstAsync();

            return (info.SectorName, info.ItemNames);
        }

        private Task<string> LabNameAsync(int labId)
            => this.dbContext.Labs.Where(l => l.Id == labId).Select(l => l.Name).FirstAsync();

        private Task<string> UserNameAsync(string userId)
            => this.dbContext.Users.Where(u => u.Id == userId).Select(u => u.UserName!).FirstAsync();
    }
}
