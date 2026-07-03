using System;
using System.Collections.Generic;
using Shop.Domain.Events;

namespace Shop.Domain.Entities
{
    public class Order
    {
        public Guid Id { get; private set; }
        public string CustomerName { get; private set; } = string.Empty;
        public decimal TotalAmount { get; private set; }
        public DateTime CreateAt { get; private set; }
        public string Status { get; private set; } = "Pending";

        private readonly List<IDomainEvent> _domainEvents = new();
        public IReadOnlyCollection<IDomainEvent> DomainEvents => _domainEvents.AsReadOnly();

        // Constructor rỗng bắt buộc cho EF Core
        private Order() { }

        // Constructor chính: Nơi bảo vệ Invariant và nạp Event
        public Order(Guid id, string customerName, decimal totalAmount)
        {
            if (totalAmount <= 0)
                throw new ArgumentException("Tổng tiền đơn hàng phải lớn hơn 0!");

            if (string.IsNullOrEmpty(customerName))
                throw new ArgumentException("Tên khách hàng không được để trống!");

            Id = id;
            CustomerName = customerName;
            TotalAmount = totalAmount;
            Status = "Pending";
            CreateAt = DateTime.UtcNow;

            // Nạp event vào danh sách khi đối tượng được hình thành
            _domainEvents.Add(new OrderPlacedEvent(Id, CustomerName));
        }

        // Hàm static Factory Method chuẩn DDD mà tầng API/Application đang gọi
        public static Order Place(string customerName, decimal totalAmount)
        {
            // Thay vì gán { } lỗi, ta gọi thẳng Constructor ở trên để vừa check Invariant vừa sinh Event!
            var orderId = Guid.NewGuid();
            return new Order(orderId, customerName, totalAmount);
        }

        public void Cancel()
        {
            if (Status == "Shipped")
            {
                throw new InvalidOperationException("Đơn hàng đã giao thì không thể hủy");
            }
            Status = "Cancelled";

            
            _domainEvents.Add(new OrderCancelledEvent(Id, CustomerName, TotalAmount));
        }

        public void ClearDomainEvents() => _domainEvents.Clear();
    }
}