using Grpc.Core;
using GrpcApi.Api.Grpc.Protos;
using HttpBusinessLogicErrorDetails = HttpGateway.Domain.Errors.BusinessLogicErrorDetails;
using HttpErrorDetails = HttpGateway.Domain.Errors.ErrorDetails;
using HttpNotFoundErrorDetails = HttpGateway.Domain.Errors.NotFoundErrorDetails;
using HttpValidationErrorDetails = HttpGateway.Domain.Errors.ValidationErrorDetails;

namespace HttpGateway.Middleware;

public class GrpcExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;

    public GrpcExceptionHandlingMiddleware(RequestDelegate next)
    {
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (RpcException ex)
        {
            await HandleRpcExceptionAsync(context, ex);
        }
    }

    private static async Task HandleRpcExceptionAsync(HttpContext context, RpcException ex)
    {
        context.Response.ContentType = "application/json";

        int statusCode = ex.StatusCode switch
        {
            StatusCode.OK => StatusCodes.Status200OK,
            StatusCode.InvalidArgument => StatusCodes.Status400BadRequest,
            StatusCode.FailedPrecondition => StatusCodes.Status412PreconditionFailed,
            StatusCode.NotFound => StatusCodes.Status404NotFound,
            StatusCode.AlreadyExists => StatusCodes.Status409Conflict,
            StatusCode.PermissionDenied => StatusCodes.Status403Forbidden,
            StatusCode.Unauthenticated => StatusCodes.Status401Unauthorized,
            StatusCode.ResourceExhausted => StatusCodes.Status429TooManyRequests,
            StatusCode.Cancelled => StatusCodes.Status408RequestTimeout,
            StatusCode.DeadlineExceeded => StatusCodes.Status504GatewayTimeout,
            StatusCode.Unavailable => StatusCodes.Status503ServiceUnavailable,
            StatusCode.Unimplemented => StatusCodes.Status501NotImplemented,
            StatusCode.Internal => StatusCodes.Status500InternalServerError,
            StatusCode.Unknown => StatusCodes.Status500InternalServerError,
            StatusCode.Aborted => StatusCodes.Status500InternalServerError,
            StatusCode.OutOfRange => StatusCodes.Status400BadRequest,
            StatusCode.DataLoss => StatusCodes.Status500InternalServerError,
            _ => StatusCodes.Status500InternalServerError,
        };

        context.Response.StatusCode = statusCode;

        ErrorResponse? errorResponse = null;
        Metadata.Entry? entry = ex.Trailers.FirstOrDefault(t => t.Key == "error-response");
        if (entry is { ValueBytes: { } bytes } && bytes.Length > 0)
        {
            errorResponse = ErrorResponse.Parser.ParseFrom(bytes);
        }

        HttpErrorDetails body = MapToHttpError(errorResponse, ex);

        await context.Response.WriteAsJsonAsync(body);
    }

    private static HttpErrorDetails MapToHttpError(ErrorResponse? grpcError, RpcException ex)
    {
        if (grpcError is null)
        {
            return new HttpBusinessLogicErrorDetails
            {
                ErrorCode = ex.StatusCode.ToString(),
                Message = ex.Status.Detail,
                Reason = ex.Status.Detail,
            };
        }

        return grpcError.ErrorDetailsCase switch
        {
            ErrorResponse.ErrorDetailsOneofCase.ValidationError =>
                new HttpValidationErrorDetails(grpcError.ValidationError.FieldErrors)
                {
                    ErrorCode = grpcError.ErrorCode,
                    Message = grpcError.ErrorMessage,
                },
            ErrorResponse.ErrorDetailsOneofCase.NotFoundError => new HttpNotFoundErrorDetails
            {
                ErrorCode = grpcError.ErrorCode,
                Message = grpcError.ErrorMessage,
                ResourceType = grpcError.NotFoundError.ResourceType,
                ResourceId = grpcError.NotFoundError.ResourceId,
            },
            ErrorResponse.ErrorDetailsOneofCase.BusinessLogicError => new HttpBusinessLogicErrorDetails
            {
                ErrorCode = grpcError.ErrorCode,
                Message = grpcError.ErrorMessage,
                Reason = grpcError.BusinessLogicError.Reason,
            },
            ErrorResponse.ErrorDetailsOneofCase.None => new HttpBusinessLogicErrorDetails
            {
                ErrorCode = grpcError.ErrorCode,
                Message = grpcError.ErrorMessage,
                Reason = grpcError.ErrorMessage,
            },
            _ => new HttpBusinessLogicErrorDetails
            {
                ErrorCode = grpcError.ErrorCode,
                Message = grpcError.ErrorMessage,
                Reason = grpcError.ErrorMessage,
            },
        };
    }
}