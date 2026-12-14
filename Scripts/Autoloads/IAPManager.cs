using Godot;
using System;

public partial class IAPManager : Node
{
    public static IAPManager Instance { get; private set; }
    
    private const string IAP_INFINITE_TIME = "infinite_time";
    private const string IAP_REMOVE_ADS = "remove_ads";
    private const string IAP_EXTRA_LIVES = "extra_lives_5";
    
    [Signal] public delegate void PurchaseCompletedEventHandler(string productId, bool success);
    [Signal] public delegate void PurchaseFailedEventHandler(string productId, string error);
    
    private bool _isInitialized = false;
    private bool _hasInfiniteTime = false;
    private bool _hasRemovedAds = false;
    
    public override void _Ready()
    {
        Instance = this;
        InitializeIAP();
    }
    
    private void InitializeIAP()
    {
        // Initialize Google Play Billing
        // Placeholder for Godot Google Play Billing plugin
        _isInitialized = true;
        LoadPurchaseState();
        GD.Print("IAP Manager initialized (placeholder)");
    }
    
    private void LoadPurchaseState()
    {
        _hasInfiniteTime = (bool)ProjectSettings.GetSetting("application/has_infinite_time", false);
        _hasRemovedAds = (bool)ProjectSettings.GetSetting("application/has_removed_ads", false);
    }
    
    public bool HasInfiniteTime => _hasInfiniteTime;
    public bool HasRemovedAds => _hasRemovedAds;
    public bool HasExtraLives => false; // Consumable
    
    public async void PurchaseInfiniteTime()
    {
        if (_hasInfiniteTime)
        {
            EmitSignal(SignalName.PurchaseCompleted, IAP_INFINITE_TIME, true);
            return;
        }
        
        bool success = await PurchaseProduct(IAP_INFINITE_TIME);
        if (success)
        {
            _hasInfiniteTime = true;
            ProjectSettings.SetSetting("application/has_infinite_time", true);
            ProjectSettings.Save();
            GameManager.Instance?.SetFallbackMode(false); // Infinite time = no lives needed
        }
        EmitSignal(SignalName.PurchaseCompleted, IAP_INFINITE_TIME, success);
    }
    
    public async void PurchaseRemoveAds()
    {
        if (_hasRemovedAds)
        {
            EmitSignal(SignalName.PurchaseCompleted, IAP_REMOVE_ADS, true);
            return;
        }
        
        bool success = await PurchaseProduct(IAP_REMOVE_ADS);
        if (success)
        {
            _hasRemovedAds = true;
            ProjectSettings.SetSetting("application/has_removed_ads", true);
            ProjectSettings.Save();
            AdManager.Instance?.DisableAds();
        }
        EmitSignal(SignalName.PurchaseCompleted, IAP_REMOVE_ADS, success);
    }
    
    public async void PurchaseExtraLives(int count = 5)
    {
        bool success = await PurchaseProduct($"{IAP_EXTRA_LIVES}_{count}");
        if (success)
        {
            GameManager.Instance?.Lives += count;
        }
        EmitSignal(SignalName.PurchaseCompleted, $"{IAP_EXTRA_LIVES}_{count}", success);
    }
    
    private async System.Threading.Tasks.Task<bool> PurchaseProduct(string productId)
    {
        // Placeholder for Google Play Billing integration
        // In real implementation, use GodotGooglePlayBilling plugin
        
        GD.Print($"Purchasing: {productId}");
        
        // Simulate purchase flow
        await ToSignal(GetTree().CreateTimer(1.0), "timeout");
        
        // Simulate success for testing
        bool success = true; // In real: await billingClient.PurchaseAsync(productId);
        
        if (!success)
        {
            EmitSignal(SignalName.PurchaseFailed, productId, "Purchase failed or cancelled");
        }
        
        return success;
    }
    
    public void RestorePurchases()
    {
        // Restore from Google Play
        GD.Print("Restoring purchases...");
        // Placeholder
    }
    
    public bool IsProductOwned(string productId)
    {
        return productId switch
        {
            IAP_INFINITE_TIME => _hasInfiniteTime,
            IAP_REMOVE_ADS => _hasRemovedAds,
            _ => false
        };
    }
    
    public string GetProductPrice(string productId)
    {
        // Fetch from Play Console
        return productId switch
        {
            IAP_INFINITE_TIME => "$4.99",
            IAP_REMOVE_ADS => "$2.99",
            _ => "$0.99"
        };
    }
}
