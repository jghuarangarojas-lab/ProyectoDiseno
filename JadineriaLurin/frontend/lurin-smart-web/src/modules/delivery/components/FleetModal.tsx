import { useState } from 'react';
import toast from 'react-hot-toast';
import { Modal } from '../../../components/common/Modal';
import { deliveryApi, deliveryApiMessage } from '../services/deliveryApi';
import type { CreateVehiculoDto, Vehiculo } from '../types/delivery.types';
import { getCodeInputClass } from '../../../utils/codeInputClass';

interface FleetModalProps {
  isOpen: boolean;
  onClose: () => void;
  onCreated: (vehiculo: Vehiculo) => void;
}

const initialForm: CreateVehiculoDto = {
  placa: '',
  marcaModelo: '',
  capacidadKg: 1000,
  capacidadVolumenM3: 5,
};

export const FleetModal: React.FC<FleetModalProps> = ({ isOpen, onClose, onCreated }) => {
  const [form, setForm] = useState<CreateVehiculoDto>(initialForm);
  const [submitting, setSubmitting] = useState(false);

  const handleClose = () => {
    if (submitting) return;
    setForm(initialForm);
    onClose();
  };

  const handleSubmit = async (event: React.FormEvent) => {
    event.preventDefault();
    setSubmitting(true);
    try {
      const vehiculo = await deliveryApi.createVehicle({
        placa: form.placa.trim().toUpperCase(),
        marcaModelo: form.marcaModelo.trim(),
        capacidadKg: Number(form.capacidadKg),
        capacidadVolumenM3: Number(form.capacidadVolumenM3),
      });
      toast.success(`Vehículo ${vehiculo.placa} registrado.`);
      setForm(initialForm);
      onCreated(vehiculo);
      onClose();
    } catch (error) {
      toast.error(deliveryApiMessage(error));
    } finally {
      setSubmitting(false);
    }
  };

  const inputClass =
    'w-full rounded-lg border border-slate-300 px-3 py-2 text-sm outline-none focus:border-emerald-500 focus:ring-2 focus:ring-emerald-100';

  return (
    <Modal isOpen={isOpen} onClose={handleClose} title="Registrar vehículo" maxWidth="max-w-lg">
      <form onSubmit={handleSubmit} className="space-y-4">
        <div className="grid grid-cols-1 gap-4 sm:grid-cols-2">
          <label className="space-y-1">
            <span className="text-sm font-medium text-slate-700">Placa</span>
            <input
              className={getCodeInputClass(form.placa, 'w-full rounded-lg border px-3 py-2 text-sm outline-none focus:ring-2')}
              value={form.placa}
              onChange={(event) => setForm({ ...form, placa: event.target.value })}
              placeholder="ABC-123"
              maxLength={20}
              required
            />
          </label>
          <label className="space-y-1">
            <span className="text-sm font-medium text-slate-700">Marca / modelo</span>
            <input
              className={inputClass}
              value={form.marcaModelo}
              onChange={(event) => setForm({ ...form, marcaModelo: event.target.value })}
              placeholder="Toyota Hilux"
              maxLength={120}
              required
            />
          </label>
          <label className="space-y-1">
            <span className="text-sm font-medium text-slate-700">Capacidad (kg)</span>
            <input
              className={inputClass}
              type="number"
              min="0.001"
              step="0.001"
              value={form.capacidadKg}
              onChange={(event) => setForm({ ...form, capacidadKg: Number(event.target.value) })}
              required
            />
          </label>
          <label className="space-y-1">
            <span className="text-sm font-medium text-slate-700">Capacidad (m³)</span>
            <input
              className={inputClass}
              type="number"
              min="0.001"
              step="0.001"
              value={form.capacidadVolumenM3}
              onChange={(event) => setForm({ ...form, capacidadVolumenM3: Number(event.target.value) })}
              required
            />
          </label>
        </div>

        <div className="flex justify-end gap-2 border-t border-slate-200 pt-4">
          <button
            type="button"
            onClick={handleClose}
            className="rounded-lg border border-slate-300 px-4 py-2 text-sm font-medium text-slate-700 hover:bg-slate-50"
          >
            Cancelar
          </button>
          <button
            type="submit"
            disabled={submitting}
            className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700 disabled:opacity-60"
          >
            {submitting ? 'Guardando...' : 'Guardar vehículo'}
          </button>
        </div>
      </form>
    </Modal>
  );
};
