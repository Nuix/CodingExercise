package com.nuix.investmentperformance.api;

import com.nuix.investmentperformance.dto.ApiError;
import com.nuix.investmentperformance.pricing.PriceUnavailableException;
import com.nuix.investmentperformance.service.InvestmentNotFoundException;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.validation.ConstraintViolationException;
import org.slf4j.Logger;
import org.slf4j.LoggerFactory;
import org.springframework.http.HttpStatus;
import org.springframework.http.ResponseEntity;
import org.springframework.web.HttpRequestMethodNotSupportedException;
import org.springframework.web.bind.annotation.ExceptionHandler;
import org.springframework.web.bind.annotation.RestControllerAdvice;
import org.springframework.web.method.annotation.HandlerMethodValidationException;
import org.springframework.web.method.annotation.MethodArgumentTypeMismatchException;
import org.springframework.web.servlet.resource.NoResourceFoundException;

import java.time.Instant;

/**
 * Maps every failure to the same JSON error body. Expected problems get a clear message;
 * unexpected ones are logged with the stack trace but never leak it to the caller.
 */
@RestControllerAdvice
public class GlobalExceptionHandler {

    private static final Logger log = LoggerFactory.getLogger(GlobalExceptionHandler.class);

    @ExceptionHandler(InvestmentNotFoundException.class)
    public ResponseEntity<ApiError> handleNotFound(InvestmentNotFoundException ex, HttpServletRequest request) {
        return build(HttpStatus.NOT_FOUND, ex.getMessage(), request);
    }

    @ExceptionHandler(NoResourceFoundException.class)
    public ResponseEntity<ApiError> handleUnknownPath(NoResourceFoundException ex, HttpServletRequest request) {
        return build(HttpStatus.NOT_FOUND, "No resource exists at this path.", request);
    }

    @ExceptionHandler({
            MethodArgumentTypeMismatchException.class,
            ConstraintViolationException.class,
            HandlerMethodValidationException.class})
    public ResponseEntity<ApiError> handleBadInput(Exception ex, HttpServletRequest request) {
        log.warn("Rejected invalid request {}: {}", request.getRequestURI(), ex.getMessage());
        return build(HttpStatus.BAD_REQUEST, "User and investment ids must be positive whole numbers.", request);
    }

    @ExceptionHandler(HttpRequestMethodNotSupportedException.class)
    public ResponseEntity<ApiError> handleMethodNotAllowed(HttpRequestMethodNotSupportedException ex,
                                                           HttpServletRequest request) {
        return build(HttpStatus.METHOD_NOT_ALLOWED, "This endpoint only supports GET.", request);
    }

    @ExceptionHandler(PriceUnavailableException.class)
    public ResponseEntity<ApiError> handlePriceUnavailable(PriceUnavailableException ex, HttpServletRequest request) {
        log.error("Price lookup failed: {}", ex.getMessage());
        return build(HttpStatus.SERVICE_UNAVAILABLE,
                "The current price could not be retrieved. Please try again later.", request);
    }

    @ExceptionHandler(Exception.class)
    public ResponseEntity<ApiError> handleUnexpected(Exception ex, HttpServletRequest request) {
        log.error("Unexpected error handling {} {}", request.getMethod(), request.getRequestURI(), ex);
        return build(HttpStatus.INTERNAL_SERVER_ERROR, "An unexpected error occurred.", request);
    }

    private ResponseEntity<ApiError> build(HttpStatus status, String detail, HttpServletRequest request) {
        ApiError body = new ApiError(
                status.value(), status.getReasonPhrase(), detail, request.getRequestURI(), Instant.now());
        return ResponseEntity.status(status).body(body);
    }
}
