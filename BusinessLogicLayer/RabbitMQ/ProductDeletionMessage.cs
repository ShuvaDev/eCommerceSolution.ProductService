namespace eCommerce.ProductsService.BusinessLogicLayer.RabbitMQ;

public record ProductDeletionMessage(Guid ProductId, string? ProductName);
