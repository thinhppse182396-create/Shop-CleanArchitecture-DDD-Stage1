using System;
using Shop.Domain.Entities;
using Xunit;

namespace Shop.Domain.Tests;

public class OrderTests
{
    [Fact]
    public void PlaceOrder_ShouldThrowException_WhenCustomerNameIsEmpty()
    {
        var totalAmount = 100000;
        string invalidCustomerName = "";
        Assert.Throws<Exception>(() =>
        {
            Order.Place(invalidCustomerName, totalAmount);
        });
    }
    // KHIÊN 2: Chặn số tiền âm hoặc bằng 0 (Hàm mới dán thêm)
    [Fact]
    public void PlaceOrder_ShouldThrowException_WhenTotalAmountIsLessThanOrEqualZero()
    {
        // Arrange (Chuẩn bị)
        var customerName = "Thịnh Master";
        var invalidAmount = -50000; // Cố tình truyền tiền âm để test bộ lọc

        // Act & Assert (Chạy & Kiểm tra)
        Assert.Throws<Exception>(() =>
        {
            Order.Place(customerName, invalidAmount);
        });
    }
}