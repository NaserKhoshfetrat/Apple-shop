# Running the Apple Shop project for the first time

## Prerequisites

- **RabbitMQ** must be installed and running **before** starting the services.
- Update the RabbitMQ credentials in the relevant `appsettings.json` files (replace the example values with your own):

```json
"RabbitMQ": {
  "HostName": "192.168.1.102",
  "UserName": "user",
  "Password": "password",
  "Port": 5672
}
```


## How to run the project

1. Change the connection string in `environment` variables or `appsettings.json` and run migrations for the following projects (6 databases will be created):
   - `AppleShop.Services.CouponApi`
   - `AppleShop.Services.Email`
   - `AppleShop.Services.Identity`
   - `AppleShop.Services.OrderApi`
   - `AppleShop.Services.ProductApi`
   - `AppleShop.Services.ShoppingCartApi`
