using HospitalResilience.Services;
using Polly;
using Polly.Extensions.Http;

var builder = WebApplication.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "Hospital Resilience API",
        Version = "v1",
        Description = "Demonstrates Polly resilience patterns: Retry, Timeout, Circuit Breaker"
    });
});

// ========================================
// CONFIGURE POLLY RESILIENCE POLICIES
// ========================================

// POLICY 1: RETRY with Exponential Backoff
// Retries 3 times: wait 1s, 2s, 4s between retries
var retryPolicy = HttpPolicyExtensions
    .HandleTransientHttpError() // Handles 5xx and 408 (timeout)
    .WaitAndRetryAsync(
        retryCount: 3,
        sleepDurationProvider: attempt => TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)), // 1s, 2s, 4s
        onRetry: (outcome, timespan, retryAttempt, context) =>
        {
            // This logs every retry attempt
            Console.WriteLine($"RETRY #{retryAttempt} after {timespan.TotalSeconds}s delay. " +
                            $"Reason: {outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString()}");
        });

// POLICY 2: TIMEOUT
// Cancel request if it takes more than 10 seconds
var timeoutPolicy = Policy.TimeoutAsync<HttpResponseMessage>(
    timeout: TimeSpan.FromSeconds(10),
    onTimeoutAsync: (context, timespan, task) =>
    {
        Console.WriteLine($"TIMEOUT! Request cancelled after {timespan.TotalSeconds} seconds");
        return Task.CompletedTask;
    });

// POLICY 3: CIRCUIT BREAKER
// After 3 consecutive failures, block requests for 30 seconds
var circuitBreakerPolicy = HttpPolicyExtensions
    .HandleTransientHttpError()
    .CircuitBreakerAsync(
        handledEventsAllowedBeforeBreaking: 3,  // Open after 3 failures
        durationOfBreak: TimeSpan.FromSeconds(30), // Stay open for 30 seconds
        onBreak: (outcome, breakDelay) =>
        {
            Console.WriteLine($"CIRCUIT BREAKER OPENED! Blocking requests for {breakDelay.TotalSeconds}s. " +
                            $"Reason: {outcome.Exception?.Message ?? outcome.Result?.StatusCode.ToString()}");
            LabService.Status.CircuitState = "Open";
        },
        onReset: () =>
        {
            Console.WriteLine("CIRCUIT BREAKER RESET! Requests will flow normally.");
            LabService.Status.CircuitState = "Closed";
        },
        onHalfOpen: () =>
        {
            Console.WriteLine("CIRCUIT BREAKER HALF-OPEN. Testing with one request...");
            LabService.Status.CircuitState = "HalfOpen";
        });

// COMBINE ALL POLICIES
// Order matters: Timeout wraps Retry wraps CircuitBreaker
// timeout(retry(circuitBreaker(request)))
var combinedPolicy = Policy.WrapAsync(timeoutPolicy, retryPolicy, circuitBreakerPolicy);

// Register HttpClient with Polly policies for LabService
builder.Services.AddHttpClient<LabService>(client =>
{
    // Base address for the mock lab service (same project for demo)
    client.BaseAddress = new Uri("https://localhost:7001/api/mock-lab-service/");
})
.AddPolicyHandler(combinedPolicy); // Apply all Polly policies

var app = builder.Build();

// Configure pipeline
app.UseSwagger();
app.UseSwaggerUI();
app.UseHttpsRedirection();
app.UseAuthorization();
app.MapControllers();

// Show the port being used
app.Urls.Add("https://localhost:7001");

Console.WriteLine("==========================================");
Console.WriteLine("Hospital Resilience API Started");
Console.WriteLine("==========================================");
Console.WriteLine("Swagger UI: https://localhost:7001/swagger");
Console.WriteLine("");
Console.WriteLine("Test Steps:");
Console.WriteLine("1. First, set failure mode: POST /api/mock-lab-service/set-failure-mode/{mode}");
Console.WriteLine("   Modes: none, intermittent, slow, down");
Console.WriteLine("2. Then call: GET /api/lab/results/{patientId}");
Console.WriteLine("3. Watch the console for Polly in action!");
Console.WriteLine("==========================================");

app.Run();
