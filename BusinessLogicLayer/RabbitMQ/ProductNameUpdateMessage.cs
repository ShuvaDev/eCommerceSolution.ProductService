namespace eCommerce.ProductsService.BusinessLogicLayer.RabbitMQ;

public record ProductNameUpdateMessage(Guid ProductId, string? ProductName);
