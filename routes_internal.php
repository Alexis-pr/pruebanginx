<?php

use App\Http\Controllers\Internal\MailController;
use App\Http\Middleware\InternalRequestMiddleware;
use Illuminate\Support\Facades\Route;

/*
 * Rutas internas — solo accesibles desde ASP.NET.
 * Nginx bloquea /mail/* desde el exterior.
 * InternalRequestMiddleware valida el X-Internal-Token.
 */
Route::prefix('mail')
    ->middleware(InternalRequestMiddleware::class)
    ->group(function () {

        // Correo de confirmación de compra + QR adjunto
        Route::post('/ticket-confirmation', [MailController::class, 'ticketConfirmation']);

        // Notificación de cambio en evento favorito
        Route::post('/event-update', [MailController::class, 'eventUpdate']);

        // Notificación de respuesta a PQRS
        Route::post('/pqrs-response', [MailController::class, 'pqrsResponse']);
    });
