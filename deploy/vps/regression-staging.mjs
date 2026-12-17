// Recorrido sintetico sobre staging. Recibe cuentas por stdin; nunca imprime claves ni tokens.
import fs from 'node:fs/promises';
import path from 'node:path';
import crypto from 'node:crypto';
import assert from 'node:assert/strict';

const input = [];
for await (const chunk of process.stdin) input.push(chunk);
const config = JSON.parse(Buffer.concat(input).toString('utf8'));
const base = config.url;
assert.match(base, /^https:\/\/staging\.[a-zA-Z0-9.-]+(?::[0-9]+)?$/);
const destination = path.resolve(process.argv[2] || 'TestResults/regresion-staging.json');
const run = `QA-${new Date().toISOString().replace(/\D/g, '').slice(0, 14)}`;
const report = { environment: 'staging', base, run, startedAtUtc: new Date().toISOString(), requests: [], fixtures: {}, verified: false };
const sessions = {};
const roles = ['ADMIN', 'SECRETARIA', 'DIRECCION_TECNICA', 'ANALISTA', 'AUDITOR', 'CLIENTE'];
await fs.mkdir(path.dirname(destination), { recursive: true });
const save = () => fs.writeFile(destination, JSON.stringify(report, null, 2) + '\n');

async function request(role, method, route, body, expected = [200], extra = {}) {
  const headers = { 'Accept-Encoding': 'identity', ...extra };
  if (sessions[role]?.token) headers.Authorization = `Bearer ${sessions[role].token}`;
  if (body !== undefined && !(body instanceof FormData)) headers['Content-Type'] = 'application/json';
  const response = await fetch(base + route, { method, headers,
    ...(body !== undefined ? { body: body instanceof FormData ? body : JSON.stringify(body) } : {}),
    signal: AbortSignal.timeout(45000) });
  const bytes = Buffer.from(await response.arrayBuffer());
  let data;
  if (response.headers.get('content-type')?.includes('json') && bytes.length) data = JSON.parse(bytes.toString('utf8'));
  report.requests.push({ role: role || 'ANONIMO', method, route, status: response.status, expected,
    ...(response.headers.has('etag') ? { etag: response.headers.get('etag') } : {}) });
  await save();
  assert.ok(expected.includes(response.status), `${method} ${route}: HTTP ${response.status}; ${data?.title || ''} ${JSON.stringify(data?.errors || {})}`);
  return { data, bytes, etag: response.headers.get('etag'), cookie: (response.headers.get('set-cookie') || '').split(';')[0] };
}
const get = (role, route) => request(role, 'GET', route);
const post = (role, route, body, expected, headers) => request(role, 'POST', route, body, expected, headers);
const key = (name) => ({ 'Idempotency-Key': `${run}-${name}` });
const match = (version) => ({ 'If-Match': `"${version}"` });

try {
  await get(null, '/health/ready');
  await get(null, '/login');
  await request(null, 'GET', '/api/v1/usuarios/', undefined, [401]);
  for (const role of roles) {
    assert.ok(config.accounts[role]?.email && config.accounts[role]?.password, `Falta cuenta ${role}`);
    const { data, cookie } = await post(null, '/api/v1/auth/login', {
      email: config.accounts[role].email, clave: config.accounts[role].password,
    });
    assert.ok(data.usuario.roles.includes(role));
    sessions[role] = { token: data.accessToken, cookie };
    await get(role, '/api/v1/auth/me');
  }
  await request('CLIENTE', 'GET', '/api/v1/usuarios/', undefined, [403]);
  await request('ANALISTA', 'GET', '/api/v1/catalogo/listas-precio', undefined, [403]);
  await get('AUDITOR', '/api/v1/auditoria/opciones');
  await request('AUDITOR', 'POST', '/api/v1/catalogo/analisis-basico', {}, [403]);

  let analysis, formula, solicitud, quote;
  if (config.fixtures?.ordenId) {
    report.fixtures = config.fixtures;
    analysis = { id: config.fixtures.analysisId };
    formula = { id: config.fixtures.formulaId };
    solicitud = { id: config.fixtures.solicitudId, numeroOrden: config.fixtures.numeroOrden };
  } else {
    analysis = (await post('SECRETARIA', '/api/v1/catalogo/analisis-basico', {
      codigo: run, descripcion: 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN / regresión', valorUnitarioSinIva: 10,
    }, [201])).data;
    report.fixtures.analysisId = analysis.id;
    formula = (await post('DIRECCION_TECNICA', '/api/v1/formulas', {
      analisisId: analysis.id, nombre: `PROTOTIPO ${run}`, metodoNorma: 'Método sintético para regresión',
      expresion: 'resultado', unidadResultado: 'u', escalaResultado: 2, variables: [], tipoConfiguracion: 'resultadoDirecto',
    }, [201])).data;
    report.fixtures.formulaId = formula.id;
    const client = config.accounts.CLIENTE;
    const identification = '09' + crypto.randomInt(10000000, 99999999);
    solicitud = (await post('SECRETARIA', '/api/v1/solicitudes', {
      cliente: { identificacion: identification, razonSocial: `PROTOTIPO ${run}`, email: client.email, direccion: 'Dirección sintética' },
      datosInforme: { razonSocial: `PROTOTIPO ${run}`, destinatario: 'Calidad / prueba', identificacion: identification, email: client.email, direccion: 'Dirección sintética' },
      tipoServicio: 'FISICOQUIMICO', casoEstudioId: null,
      muestras: [{ nombre: 'Muestra de regresión', matriz: 'Agua', cantidad: '1 L', conservacion: 'ambiente',
        descripcion: 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN', muestraTomadaPor: 'Cliente', analisisIds: [analysis.id] }],
      analisisIds: [analysis.id], entrega: { formaInforme: 'digital' },
    }, [201])).data;
    report.fixtures.solicitudId = solicitud.id;
    report.fixtures.numeroOrden = solicitud.numeroOrden;
    await post('SECRETARIA', `/api/v1/solicitudes/${solicitud.id}/validar`);
    await post('SECRETARIA', `/api/v1/solicitudes/${solicitud.id}/enviar-revision`, undefined, [202]);
    await post('CLIENTE', `/api/v1/portal/solicitudes/${solicitud.id}/respuesta`, { decision: 'APROBAR' }, [200], key('solicitud'));
    quote = (await post('SECRETARIA', `/api/v1/solicitudes/${solicitud.id}/cotizaciones`, {}, [201])).data;
    report.fixtures.cotizacionId = quote.id;
    quote = (await request('SECRETARIA', 'PUT', `/api/v1/cotizaciones/${quote.id}`, {
      lineas: [{ analisisId: analysis.id, cantidad: 1, formulaVersionId: formula.id }], observaciones: `PROTOTIPO ${run}`,
    }, [200], match(quote.version))).data;
    const document = (await get('SECRETARIA', `/api/v1/cotizaciones/${quote.id}/datos-documento`)).data;
    await request('SECRETARIA', 'PUT', `/api/v1/cotizaciones/${quote.id}/datos-documento`, {
      datos: { ...document.datos, titulo: `PROTOTIPO — NO VÁLIDO PARA EMISIÓN / ${run}`, destinatario: 'Prueba de regresión' },
      versionSolicitud: document.versionSolicitud, sincronizarSolicitud: false, motivo: 'Verificación sintética de staging',
    }, [200], match(document.version));
    quote = (await get('SECRETARIA', `/api/v1/cotizaciones/${quote.id}`)).data;
    quote = (await post('SECRETARIA', `/api/v1/cotizaciones/${quote.id}/emitir`, undefined, [200], { ...match(quote.version), ...key('cotizacion') })).data;
    const cotizacionPdf = await get('CLIENTE', `/api/v1/portal/cotizaciones/${quote.id}/documento`);
    assert.equal(cotizacionPdf.bytes.subarray(0, 5).toString(), '%PDF-');
    await post('CLIENTE', `/api/v1/portal/cotizaciones/${quote.id}/respuesta`, { decision: 'APROBAR', comentario: 'Regresión sintética' }, [200], key('decision'));
    await post('SECRETARIA', `/api/v1/procesos/${solicitud.numeroOrden}/pago`, {
      pagado: true, fecha: new Date().toISOString().slice(0, 10), referencia: run, observacion: 'Sin transacción bancaria real / PROTOTIPO',
    }, [200], key('pago'));
  }
  const orders = (await get('ANALISTA', '/api/v1/ot/bandeja-general')).data;
  let order = orders.find(item => item.numeroOrden === solicitud.numeroOrden);
  assert.ok(order, 'La OT debe generarse automáticamente');
  report.fixtures.ordenId = order.id;
  await post('ANALISTA', `/api/v1/ot/${order.id}/tomar`, undefined, [200, 201]);
  order = (await get('ANALISTA', `/api/v1/ot/${order.id}`)).data;
  const otAnalysis = order.analisis.find(item => item.analisisId === analysis.id);
  assert.ok(otAnalysis);
  await post('ANALISTA', `/api/v1/ot/${order.id}/analisis/${otAnalysis.id}/tomar`);
  const samples = (await get('ANALISTA', `/api/v1/ot/${order.id}/muestras`)).data;
  await request('ANALISTA', 'PUT', `/api/v1/ot/${order.id}/muestras/recepcion`, {
    muestras: samples.muestras.map(item => ({ muestraId: item.id, temperaturaRecepcion: 'Ambiente', contenidoDeclarado: '1 L', contenidoEncontrado: '1 L', tipoEnvase: 'Botella' })),
  }, [200], match(samples.version));
  const form = await get('ANALISTA', `/api/v1/ot/${order.id}/analisis/${otAnalysis.id}/formulario`);
  const values = Object.fromEntries(form.data.campos.map(field => [field.clave, '10.50']));
  const saved = await request('ANALISTA', 'PUT', `/api/v1/resultados/${form.data.resultadoId}`, {
    formulaVersionId: formula.id, valores: values,
  }, [200], { 'If-Match': form.etag });
  await request('ANALISTA', 'PUT', `/api/v1/resultados/${form.data.resultadoId}`, {
    formulaVersionId: formula.id, valores: values,
  }, [412], { 'If-Match': form.etag });
  await post('ANALISTA', `/api/v1/ot/${order.id}/analisis/${otAnalysis.id}/completar`, undefined, [200], { 'If-Match': saved.etag });
  await post('ANALISTA', `/api/v1/ot/${order.id}/enviar-a-informe`);
  let informe = (await post('DIRECCION_TECNICA', `/api/v1/ot/${order.id}/informes/vista-previa`)).data;
  const editable = (await get('DIRECCION_TECNICA', `/api/v1/informes/${informe.id}/datos`)).data;
  const datos = editable.datos;
  const reviewed = (await request('DIRECCION_TECNICA', 'PUT', `/api/v1/informes/${informe.id}/complementos`, {
    ...datos, snapshotSha256: editable.snapshotSha256, sincronizarOrigen: true, origenSha256: editable.origen.sha256,
    periodoEnsayo: 'Prueba sintética 2026-12-17', temperaturaRecepcion: 'Ambiente', contenidoEncontrado: '1 L',
    notas: 'PROTOTIPO — NO VÁLIDO PARA EMISIÓN / regresión automatizada de staging',
  })).data;
  informe.id = reviewed.informeId || informe.id;
  const list = (await get('DIRECCION_TECNICA', '/api/v1/informes')).data;
  const current = list.find(item => item.ordenTrabajoId === order.id);
  assert.ok(current?.informeId);
  informe.id = current.informeId;
  report.fixtures.informeId = informe.id;
  await post('DIRECCION_TECNICA', `/api/v1/informes/${informe.id}/enviar-vista-previa`, undefined, [202]);
  await get('CLIENTE', `/api/v1/portal/informes/${informe.id}/vista-previa`);
  const emitted = (await post('DIRECCION_TECNICA', `/api/v1/informes/${informe.id}/emitir-final`, { conFirmaYSello: false }, [200], key('informe'))).data;
  assert.equal(emitted.estado, 'Emitido');
  const finalPdf = await get('CLIENTE', `/api/v1/portal/informes/${informe.id}/documento`);
  assert.equal(finalPdf.bytes.subarray(0, 5).toString(), '%PDF-');
  assert.equal(crypto.createHash('sha256').update(finalPdf.bytes).digest('hex'), emitted.sha256);
  const pdfPath = destination.replace(/\.json$/, '.pdf');
  await fs.writeFile(pdfPath, finalPdf.bytes);
  report.finalDocument = { sha256: emitted.sha256, bytes: finalPdf.bytes.length, file: path.basename(pdfPath), synthetic: true };
  await get('AUDITOR', '/api/v1/auditoria/opciones');
  await get('CLIENTE', '/api/v1/portal/informes');
  await get('ADMIN', '/api/v1/plantillas-documento');
  report.verified = true;
} catch (error) {
  report.error = error.message;
  process.exitCode = 1;
} finally {
  for (const role of roles) {
    if (!sessions[role]?.cookie) continue;
    try { await post(null, '/api/v1/auth/logout', undefined, [204], { Cookie: sessions[role].cookie }); }
    catch { report.verified = false; process.exitCode = 1; }
    sessions[role] = null;
  }
  report.finishedAtUtc = new Date().toISOString();
  await save();
  console.log(JSON.stringify({ environment: 'staging', run, verified: report.verified, requests: report.requests.length, error: report.error, fixtures: report.fixtures }));
}
