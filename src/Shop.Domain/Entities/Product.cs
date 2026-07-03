using System;
using System.ComponentModel.DataAnnotations;

namespace Shop.Domain.Entities;

public class Product
{
	public Guid Id { get; set; }
	public string Name { get; set; }
	public decimal Price { get; set; }

	
	public int Stock { get; set; }

	[Timestamp]
	public byte[] RowVersion { get; set; }

}