using Microsoft.EntityFrameworkCore;
using StudentFeeLedger.Api.Database;
using StudentFeeLedger.Api.Models.DTOs;
using StudentFeeLedger.Api.Models.Entities;
using StudentFeeLedger.Api.Repositories;

namespace StudentFeeLedger.Api.Services;

public sealed class BranchService(
    AppDbContext dbContext,
    IBranchRepository branchRepository,
    IAuditLogService auditLogService) : IBranchService
{
    public async Task<BranchResponse> CreateAsync(
        CreateBranchRequest request,
        CancellationToken cancellationToken = default)
    {
        var branchName = request.BranchName.Trim();
        if (string.IsNullOrWhiteSpace(branchName))
        {
            throw new ArgumentException("Branch name is required.", nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);

        // PostgreSQL transaction advisory lock protects code allocation across
        // multiple API instances. The unique index remains the final guard.
        await dbContext.Database.ExecuteSqlRawAsync(
            "SELECT pg_advisory_xact_lock(hashtext({0}))",
            ["student-fee-ledger:branch-code"],
            cancellationToken);

        var highestCode = await branchRepository.GetHighestCodeNumberAsync(cancellationToken) ?? 0;
        if (highestCode >= 999)
        {
            throw new InvalidOperationException("No available three-digit branch code remains.");
        }

        var branch = new Branch
        {
            BranchCode = (highestCode + 1).ToString("D3"),
            BranchName = branchName,
            IsActive = true,
            CreatedAt = DateTimeOffset.UtcNow
        };

        await branchRepository.AddAsync(branch, cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            nameof(Branch),
            branch.BranchId,
            "Created",
            $"BranchCode={branch.BranchCode}",
            cancellationToken);

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(branch);
    }

    public async Task<PagedResponse<BranchResponse>> GetPageAsync(
        int page,
        int pageSize,
        bool includeInactive,
        CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);
        var skip = (page - 1) * pageSize;
        var branches = await branchRepository.GetPageAsync(
            skip,
            pageSize,
            includeInactive,
            cancellationToken);
        var totalCount = await branchRepository.CountAsync(includeInactive, cancellationToken);

        return new PagedResponse<BranchResponse>(
            branches.Select(Map).ToList(),
            page,
            pageSize,
            totalCount);
    }

    public async Task<BranchResponse?> GetByIdAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);
        return branch is null ? null : Map(branch);
    }

    public async Task<BranchResponse?> UpdateAsync(
        int branchId,
        UpdateBranchRequest request,
        CancellationToken cancellationToken = default)
    {
        var branchName = request.BranchName.Trim();
        if (string.IsNullOrWhiteSpace(branchName))
        {
            throw new ArgumentException("Branch name is required.", nameof(request));
        }

        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);
        if (branch is null)
        {
            return null;
        }

        var oldName = branch.BranchName;
        branch.BranchName = branchName;
        await dbContext.SaveChangesAsync(cancellationToken);

        await auditLogService.RecordAsync(
            nameof(Branch),
            branch.BranchId,
            "Updated",
            $"BranchCode={branch.BranchCode};OldName={oldName};NewName={branch.BranchName}",
            cancellationToken);
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return Map(branch);
    }

    public async Task<BranchResponse?> DeactivateAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);
        if (branch is null)
        {
            return null;
        }

        if (branch.IsActive)
        {
            branch.IsActive = false;
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogService.RecordAsync(
                nameof(Branch),
                branch.BranchId,
                "Deactivated",
                $"BranchCode={branch.BranchCode}",
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Map(branch);
    }

    public async Task<BranchResponse?> ActivateAsync(
        int branchId,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await dbContext.Database.BeginTransactionAsync(cancellationToken);
        var branch = await branchRepository.GetByIdAsync(branchId, cancellationToken);
        if (branch is null)
        {
            return null;
        }

        if (!branch.IsActive)
        {
            branch.IsActive = true;
            await dbContext.SaveChangesAsync(cancellationToken);
            await auditLogService.RecordAsync(
                nameof(Branch),
                branch.BranchId,
                "Activated",
                $"BranchCode={branch.BranchCode}",
                cancellationToken);
            await dbContext.SaveChangesAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Map(branch);
    }

    private static BranchResponse Map(Branch branch) =>
        new(branch.BranchId, branch.BranchCode, branch.BranchName, branch.IsActive);
}
