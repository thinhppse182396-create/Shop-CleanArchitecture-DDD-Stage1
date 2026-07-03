using Xunit;
using System.Reflection;
using System.Linq;

namespace Shop.Domain.Tests;

public class ArchitectureTests
{
    [Fact]
    public void OrderModule_Should_Not_Directly_Reference_UserModule()
    {
        // Arrange
        var applicationAssembly = Assembly.Load("Shop.Application");

        // Act: Tìm xem có class nào thuộc Order lại đi import/giao tiếp trực tiếp với namespace UserModule không
        var orderTypes = applicationAssembly.GetTypes()
            .Where(t => t.Namespace != null && t.Namespace.Contains("Shop.Application.Services"))
            .ToList();

        bool hasDirectReference = false;
        foreach (var type in orderTypes)
        {
            // Kiểm tra các trường (fields), thuộc tính (properties) xem có dính dáng tới UserModule cụ thể không
            var fields = type.GetFields(BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Public);
            if (fields.Any(f => f.FieldType.Namespace != null && f.FieldType.Namespace.Contains("UserModule")))
            {
                hasDirectReference = true;
                break;
            }
        }

        // Assert: Nếu không có tham chiếu trực tiếp nào -> Đạt chuẩn Bounded Context!
        Assert.False(hasDirectReference, "Lỗi kiến trúc! Order Module đang tham chiếu trực tiếp tới User Module thay vì dùng Event!");
    }
}