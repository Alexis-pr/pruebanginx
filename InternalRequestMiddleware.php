<?php

namespace App\Http\Middleware;

use Closure;
use Illuminate\Http\Request;
use Symfony\Component\HttpFoundation\Response;

/**
 * Valida que el request venga de ASP.NET (servicio interno).
 * Registrar en bootstrap/app.php para las rutas /mail/*.
 */
class InternalRequestMiddleware
{
    public function handle(Request $request, Closure $next): Response
    {
        $incoming = $request->header('X-Internal-Token');
        $expected = config('services.internal.secret');

        // hash_equals previene timing attacks
        if (empty($incoming) || !hash_equals($expected, $incoming)) {
            return response()->json([
                'error' => 'Forbidden',
            ], 403);
        }

        return $next($request);
    }
}
