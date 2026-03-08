using System;
using Moq;
using OrderProcessorApp;
using Xunit;

namespace OrderProcessorApp.Tests
{
    public class OrderProcessorTests
    {
        private OrderProcessor CreateProcessor(Mock<IDatabase> databaseMock, Mock<IEmailService> emailServiceMock)
        {
            return new OrderProcessor(databaseMock.Object, emailServiceMock.Object);
        }

        private Order CreateValidOrder(decimal totalAmount = 50m)
        {
            return new Order
            {
                Id = 1,
                CustomerEmail = "test@test.com",
                TotalAmount = totalAmount,
                IsProcessed = false
            };
        }

        [Fact]
        public void ProcessOrder_WhenOrderIsNull_ThrowsArgumentNullException()
        {
            var databaseMock = new Mock<IDatabase>();
            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            Assert.Throws<ArgumentNullException>(() => processor.ProcessOrder(null));
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsZero_ReturnsFalse()
        {
            var databaseMock = new Mock<IDatabase>();
            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(0m);

            var result = processor.ProcessOrder(order);

            Assert.False(result);
            Assert.False(order.IsProcessed);
            databaseMock.Verify(d => d.Connect(), Times.Never);
            databaseMock.Verify(d => d.Save(It.IsAny<Order>()), Times.Never);
            emailServiceMock.Verify(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsNegative_ReturnsFalse()
        {
            var databaseMock = new Mock<IDatabase>();
            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(-10m);

            var result = processor.ProcessOrder(order);

            Assert.False(result);
            Assert.False(order.IsProcessed);
            databaseMock.Verify(d => d.Connect(), Times.Never);
            databaseMock.Verify(d => d.Save(It.IsAny<Order>()), Times.Never);
            emailServiceMock.Verify(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseIsNotConnected_CallsConnect()
        {
            var databaseMock = new Mock<IDatabase>();
            databaseMock.Setup(d => d.IsConnected).Returns(false);

            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(50m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
            Assert.True(order.IsProcessed);
            databaseMock.Verify(d => d.Connect(), Times.Once);
            databaseMock.Verify(d => d.Save(order), Times.Once);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseIsAlreadyConnected_DoesNotCallConnect()
        {
            var databaseMock = new Mock<IDatabase>();
            databaseMock.Setup(d => d.IsConnected).Returns(true);

            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(50m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
            Assert.True(order.IsProcessed);
            databaseMock.Verify(d => d.Connect(), Times.Never);
            databaseMock.Verify(d => d.Save(order), Times.Once);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIs100_DoesNotSendEmail()
        {
            var databaseMock = new Mock<IDatabase>();
            databaseMock.Setup(d => d.IsConnected).Returns(true);

            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(100m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
            Assert.True(order.IsProcessed);
            databaseMock.Verify(d => d.Save(order), Times.Once);
            emailServiceMock.Verify(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenTotalAmountIsGreaterThan100_SendsEmailConfirmation()
        {
            var databaseMock = new Mock<IDatabase>();
            databaseMock.Setup(d => d.IsConnected).Returns(true);

            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(150m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
            Assert.True(order.IsProcessed);
            databaseMock.Verify(d => d.Save(order), Times.Once);
            emailServiceMock.Verify(e => e.SendOrderConfirmation(order.CustomerEmail, order.Id), Times.Once);
        }

        [Fact]
        public void ProcessOrder_WhenDatabaseSaveThrowsException_ReturnsFalse()
        {
            var databaseMock = new Mock<IDatabase>();
            databaseMock.Setup(d => d.IsConnected).Returns(true);
            databaseMock.Setup(d => d.Save(It.IsAny<Order>())).Throws(new Exception("Database error"));

            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(50m);

            var result = processor.ProcessOrder(order);

            Assert.False(result);
            Assert.False(order.IsProcessed);
            emailServiceMock.Verify(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()), Times.Never);
        }

        [Fact]
        public void ProcessOrder_WhenEmailServiceThrowsException_ReturnsFalse()
        {
            var databaseMock = new Mock<IDatabase>();
            databaseMock.Setup(d => d.IsConnected).Returns(true);

            var emailServiceMock = new Mock<IEmailService>();
            emailServiceMock
                .Setup(e => e.SendOrderConfirmation(It.IsAny<string>(), It.IsAny<int>()))
                .Throws(new Exception("Email error"));

            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(150m);
            var result = processor.ProcessOrder(order);

            Assert.False(result);
            Assert.False(order.IsProcessed);
            databaseMock.Verify(d => d.Save(order), Times.Once);
            emailServiceMock.Verify(e => e.SendOrderConfirmation(order.CustomerEmail, order.Id), Times.Once);
        }

        [Fact]
        public void ProcessOrder_WhenOrderIsProcessedSuccessfully_SetsIsProcessedToTrue()
        {
            var databaseMock = new Mock<IDatabase>();
            databaseMock.Setup(d => d.IsConnected).Returns(true);

            var emailServiceMock = new Mock<IEmailService>();
            var processor = CreateProcessor(databaseMock, emailServiceMock);
            var order = CreateValidOrder(80m);

            var result = processor.ProcessOrder(order);

            Assert.True(result);
            Assert.True(order.IsProcessed);
        }
    }
}