using Google.Protobuf;
using Grpc.Core;
using Grpc.Core.Interceptors;
using GrpcApi.Api.Grpc.Protos;

namespace GrpcApi.Api.Grpc.Interceptors;

public class ErrorHandlingInterceptor : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (RpcException)
        {
            throw;
        }
        catch (ArgumentException ex)
        {
            var errorResponse = new ErrorResponse
            {
                ErrorCode = "VALIDATION_ERROR",
                ErrorMessage = ex.Message,
                ValidationError = new ValidationErrorDetails(),
            };

            errorResponse.ValidationError.FieldErrors.Add(ex.Message);

            var trailers = new Metadata
            {
                { "error-response", errorResponse.ToByteString().ToBase64() },
            };

            throw new RpcException(
                new Status(StatusCode.InvalidArgument, ex.Message),
                trailers);
        }
        catch (InvalidOperationException ex)
        {
            var errorResponse = new ErrorResponse
            {
                ErrorCode = "BUSINESS_LOGIC_ERROR",
                ErrorMessage = ex.Message,
                BusinessLogicError = new BusinessLogicErrorDetails
                {
                    Reason = ex.Message,
                },
            };

            var trailers = new Metadata
            {
                { "error-response", errorResponse.ToByteString().ToBase64() },
            };

            throw new RpcException(
                new Status(StatusCode.FailedPrecondition, ex.Message),
                trailers);
        }
        catch (KeyNotFoundException ex)
        {
            var errorResponse = new ErrorResponse
            {
                ErrorCode = "NOT_FOUND_ERROR",
                ErrorMessage = ex.Message,
                NotFoundError = new NotFoundErrorDetails
                {
                    ResourceType = "Resource",
                    ResourceId = ex.Message,
                },
            };

            var trailers = new Metadata
            {
                { "error-response", errorResponse.ToByteString().ToBase64() },
            };

            throw new RpcException(
                new Status(StatusCode.NotFound, ex.Message),
                trailers);
        }
        catch (Exception ex)
        {
            string errorMessage = ex.Message;
            string stackTrace = ex.StackTrace ?? string.Empty;

            var errorResponse = new ErrorResponse
            {
                ErrorCode = "INTERNAL_ERROR",
                ErrorMessage = errorMessage,
            };

            var trailers = new Metadata
            {
                { "error-response", errorResponse.ToByteString().ToBase64() },
            };

            if (string.IsNullOrEmpty(stackTrace))
            {
                throw new RpcException(
                    new Status(StatusCode.Internal, errorMessage),
                    trailers);
            }

            byte[] stackTraceBytes = System.Text.Encoding.UTF8.GetBytes(stackTrace);
            string stackTraceBase64 = Convert.ToBase64String(stackTraceBytes);

            trailers.Add("error-stack-trace", stackTraceBase64);

            throw new RpcException(
                new Status(StatusCode.Internal, errorMessage),
                trailers);
        }
    }
}