using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Common;
using StudentFeeLedger.Api.Contracts;
using StudentFeeLedger.Api.Data;
using StudentFeeLedger.Api.Domain;

namespace StudentFeeLedger.Api.Services;

public class BranchService
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromMinutes(10);

    private readonly AppDbContext _db;
    private readonly ICacheService _cache;
    private readonly CacheKeys _keys;

    public BranchService(AppDbContext db, ICacheService cache, CacheKeys keys)
    {
        _db = db;
        _cache = cache;
        _keys = keys;
    }

    public async Task<List<BranchView>> GetAllAsync(CancellationToken ct = default)
    {
        var cached = await _cache.GetAsync<List<BranchView>>(_keys.Branches);
        if (cached is not null) return cached;

        var branches = await _db.Branches.AsNoTracking()
            .OrderBy(b => b.Code)
            .ToListAsync(ct);

        var views = branches.Select(ToView).ToList();
        await _cache.SetAsync(_keys.Branches, views, CacheTtl);
        return views;
    }

    public async Task<BranchView> CreateAsync(CreateBranchRequest request, CancellationToken ct = default)
    {
        var name = (request.Name ?? string.Empty).Trim();
        if (name.Length == 0)
        {
            throw ApiException.BadRequest("VALIDATION_FAILED", "Branch-এর নাম দিন।",
                new[] { "Branch-এর নাম খালি রাখা যাবে না।" });
        }

        if (name.Length > 120)
        {
            throw ApiException.BadRequest("VALIDATION_FAILED", "Branch-এর নাম বেশি লম্বা।",
                new[] { "Branch-এর নাম সর্বোচ্চ ১২০ অক্ষরের।" });
        }

        if (await _db.Branches.AnyAsync(b => b.Name == name, ct))
        {
            throw ApiException.Conflict("BRANCH_EXISTS", "এই নামের branch আগে থেকেই আছে।");
        }

        for (var attempt = 0; attempt < 5; attempt++)
        {
            await using var tx = await _db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);

            var maxCode = await _db.Branches.MaxAsync(b => (int?)b.Code, ct) ?? 0;
            var branch = new Branch
            {
                Id = Guid.NewGuid(),
                Name = name,
                Code = maxCode + 1,
                NextReceiptSeq = 0,
                CreatedAt = DateTimeOffset.UtcNow
            };

            _db.Branches.Add(branch);

            try
            {
                await _db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                await _cache.RemoveAsync(_keys.Branches);
                return ToView(branch);
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync(ct);
                _db.ChangeTracker.Clear();
                if (attempt == 4)
                {
                    throw ApiException.Conflict("BRANCH_EXISTS", "এই branch তৈরি করা যায়নি, আবার চেষ্টা করুন।");
                }
            }
        }

        throw ApiException.Conflict("BRANCH_EXISTS", "এই branch তৈরি করা যায়নি, আবার চেষ্টা করুন।");
    }

    public static BranchView ToView(Branch branch) => new(
        branch.Id,
        branch.Name,
        branch.Code,
        branch.NextReceiptSeq,
        branch.Code.ToString("D3"),
        branch.CreatedAt);
}
