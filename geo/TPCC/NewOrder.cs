using GeoBenchmarks.Operations;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TPCC.Operations;

namespace TPCC.Operations
{
    public class Item
    {
        public Guid ItemId { get; set; }

        public double Price { get; set; }

        public String Name { get; set; }

        public String Data { get; set; }
    }

    public class OrderLine
    {
        public Guid OrderLineId { get; set; }

        public Guid SupplyingWarehouseId { get; set; }

        public Guid Item;

        public int Quantity { get; set; }

        public DateTime EntryDate { get; set; }

        public DateTime DeliveryDate { get; set; }
    }

    [Serializable]
    public class NewOrder : IComposedOperation<bool>
    {
        /// <summary>
        /// Warehouse identifier; constant per client.
        /// </summary>
        public Guid Warehouse;

        /// <summary>
        /// District identifier; uniformly at random from 1 - 10.
        /// </summary>
        public Guid District;

        /// <summary>
        /// Non-uniformly selected customer identifier.
        /// </summary>
        public Guid Customer;

        /// <summary>
        /// Order lines; uniformly random between 5 - 15.
        /// </summary>
        public List<OrderLine> OrderLines;

        /// <summary>
        /// Specifies that we require this transfer to be atomic.
        /// </summary>
        public bool IsTransactional => true;

        public async Task<bool> Execute(IContext context)
        {
            var TaxValue = await context.Perform(new Warehouse.GetTaxValue()
            {
                WarehouseId = Warehouse
            });

            //   i.Warehouse(W_ID).get_tax_value()
            //   ii.District(D_ID).get_order_info()
            //   iii.Customer(C_ID).get_order_info()
            //   iv.order = Create(activate) new order grain from the grain factory.
            // v.O_ID = Order.new(D_ID, C_ID_ O_ALL_LOCAL, ol_cnt).
            //vi.District(D_ID).add_new_order(O_ID)
            //   vii.For each OL_SUPPLY_W_ID // for each supplier warehouse of this tx
            //       1) listOfItemGrainIds = listOfItemGrainIds + Warehouse(OL_SUPPLY_W_ID).get_items(I_IDs)
            //   viii.For each I_ID row in listOfItemGrainIds
            //       1) itemInfo { itemName, itemData, stockData, itemPrice, districtInfo} = Item(I_ID).get_info(I_ID)
            //       2) stockInfo = { S_DATA, D_INFO} = Stock(I_ID).update_stock(I_ID, D_ID, OL_QTTY)
            //       3) Amount = itemPrice * OL_QTTY
            //       4) If I_DATA and S_DATA contain "Original"
            //           a) Item.updateBrandInfo(true)
            //       Else
            //           a) Item.updateBrandInfo(false)
            //       5) Order.addline(OL_ID, itemInfo + stockInfo) // check spec when implementing on how to update the various fields of the order line.
            //       6) TotalAmount += Amount
            //   ix.totalAmount = TotalAmount * C_DISCOUNT + W_TAX + D_TAX
            //   x.Store order.

            return true;
        }
    }
}