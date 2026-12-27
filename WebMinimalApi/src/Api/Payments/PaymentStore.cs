namespace Api.Payments
{
    /// <summary>In-memory payment storage for the sample application.</summary>
    public sealed class PaymentStore
    {
        private readonly Lock _lock = new();
        private readonly Dictionary<string, Payment> _payments = [];

        // Tracks each order's latest transaction; null while checkout is being created.
        private readonly Dictionary<string, string?> _orders = [];

        /// <summary>Reserves an order unless it is paid or already has a payment in progress.</summary>
        public bool TryReserve(string orderId)
        {
            lock (_lock)
            {
                if (_orders.TryGetValue(orderId, out var transactionId) &&
                    (transactionId is null ||
                     _payments[transactionId].Status is PaymentStatus.Pending or PaymentStatus.Paid))
                {
                    return false;
                }

                _orders[orderId] = null;
                return true;
            }
        }

        public void Release(string orderId)
        {
            lock (_lock)
            {
                _orders.Remove(orderId);
            }
        }

        public void Add(Payment payment)
        {
            lock (_lock)
            {
                _payments[payment.TransactionId] = payment;
                _orders[payment.OrderId] = payment.TransactionId;
            }
        }

        public Payment? Find(string transactionId)
        {
            lock (_lock)
            {
                return _payments.GetValueOrDefault(transactionId);
            }
        }

        /// <summary>
        /// Applies a final status. Duplicate or out-of-order notifications have no effect, except that
        /// a late payment confirmation takes precedence because the customer was charged.
        /// </summary>
        public Payment? Complete(string transactionId, PaymentStatus status)
        {
            lock (_lock)
            {
                if (!_payments.TryGetValue(transactionId, out var payment))
                {
                    return null;
                }

                if (!payment.IsOpen && status is not PaymentStatus.Paid)
                {
                    return payment;
                }

                return _payments[transactionId] = payment with { Status = status };
            }
        }
    }
}