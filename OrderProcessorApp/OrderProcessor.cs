using System;

namespace OrderProcessorApp
{
    public class OrderProcessor
    {
        private const decimal EmailNotificationThreshold = 100m;

        private readonly IDatabase _database;
        private readonly IEmailService _emailService;

        public OrderProcessor(IDatabase database, IEmailService emailService)
        {
            _database = database;
            _emailService = emailService;
        }

        public bool ProcessOrder(Order order)
        {
            if (order == null)
                throw new ArgumentNullException(nameof(order));

            if (!IsOrderAmountValid(order))
                return false;

            EnsureDatabaseConnection();

            try
            {
                SaveOrder(order);
                SendConfirmationIfNeeded(order);
                MarkOrderAsProcessed(order);

                return true;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private static bool IsOrderAmountValid(Order order)
        {
            return order.TotalAmount > 0;
        }

        private void EnsureDatabaseConnection()
        {
            if (!_database.IsConnected)
            {
                _database.Connect();
            }
        }

        private void SaveOrder(Order order)
        {
            _database.Save(order);
        }

        private void SendConfirmationIfNeeded(Order order)
        {
            if (order.TotalAmount > EmailNotificationThreshold)
            {
                _emailService.SendOrderConfirmation(order.CustomerEmail, order.Id);
            }
        }

        private static void MarkOrderAsProcessed(Order order)
        {
            order.IsProcessed = true;
        }
    }
}