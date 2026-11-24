import { SaleRequest, SaleResponse } from '../types/pos';
import { createHttpClient } from '../lib/httpClient';
import { API_BASE_URL } from '../config/api';

const client = createHttpClient({
  baseURL: API_BASE_URL,
});

export const posService = {
  async processSale(saleRequest: SaleRequest): Promise<SaleResponse> {
    const response = await client.post<SaleResponse>('/api/sales', saleRequest);
    return response.data;
  },
};
