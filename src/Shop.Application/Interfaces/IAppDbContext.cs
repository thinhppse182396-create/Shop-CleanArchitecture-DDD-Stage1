using Microsoft.EntityFrameworkCore;
using System.Threading;
using System.Threading.Tasks;
using Shop.Domain.Entities;
namespace Shop.Application.Interfaces;

public interface IAppDbContext
{
	// Đăng ký cái bảng Products vào đây để tầng Application xài ké
	DbSet<TEntity> Set<TEntity>() where TEntity : class;
	Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
	DbSet<User> Users { get; set; }
}